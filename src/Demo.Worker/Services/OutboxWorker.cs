using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Demo.Shared;
using Npgsql;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Demo.Worker.Services;

public sealed class OutboxWorker : BackgroundService
{
    private readonly string _queue;
    private readonly NpgsqlDataSource _dataSource;
    private readonly ConnectionFactory _connectionFactory;
    private readonly ILogger<OutboxWorker> _logger;

    public OutboxWorker(
        NpgsqlDataSource dataSource,
        ConnectionFactory connectionFactory,
        ILogger<OutboxWorker> logger,
        IConfiguration? configuration = null)
    {
        _queue = configuration?["RabbitMQ:Queue"] ?? "demo.school.created";
        if (string.IsNullOrWhiteSpace(_queue) || _queue.StartsWith("amq.", StringComparison.OrdinalIgnoreCase) ||
            Encoding.UTF8.GetByteCount(_queue + ".dead") > 255)
            throw new InvalidOperationException("Invalid RabbitMQ:Queue name.");

        _dataSource = dataSource;
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();
                using var channel = connection.CreateModel();

                channel.QueueDeclare(_queue + ".dead", true, false, false, null);
                channel.QueueDeclare(_queue, true, false, false, null);
                channel.ConfirmSelect();
                _logger.LogInformation("Outbox connected to queue {Queue}", _queue);

                while (!stoppingToken.IsCancellationRequested)
                {
                    var published = await PublishAsync(channel, stoppingToken);
                    var consumed = await ConsumeAsync(channel, stoppingToken);
                    if (!published && !consumed)
                        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogWarning("Outbox reconnecting after {ErrorType}", exception.GetType().Name);

                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task<bool> PublishAsync(IModel channel, CancellationToken cancellationToken)
    {
        await using var connection =
            await _dataSource.OpenConnectionAsync(cancellationToken);

        await using var transaction =
            await connection.BeginTransactionAsync(cancellationToken);

        // Parallel workerlar bitta hodisani bir vaqtda tanlamaydi.
        const string selectSql = """
            SELECT id, payload::text
            FROM outbox
            WHERE sent_at IS NULL
            ORDER BY created_at, id
            LIMIT 1
            FOR UPDATE SKIP LOCKED
            """;

        await using var selectCommand =
            new NpgsqlCommand(selectSql, connection, transaction);

        Guid eventId;
        string payload;

        await using (var reader = await selectCommand.ExecuteReaderAsync(cancellationToken))
        {
            if (!await reader.ReadAsync(cancellationToken))
                return false;

            eventId = reader.GetGuid(0);
            payload = reader.GetString(1);
        }

        using var activity = WorkerTelemetry.Activities.StartActivity("outbox publish", ActivityKind.Producer);
        activity?.SetTag("messaging.message.id", eventId.ToString());
        var properties = channel.CreateBasicProperties();
        properties.MessageId = eventId.ToString();
        properties.ContentType = "application/json";
        if (activity?.Id is { } traceParent)
            properties.Headers = new Dictionary<string, object> { ["traceparent"] = Encoding.UTF8.GetBytes(traceParent) };

        PublishConfirmed(channel, _queue, properties, Encoding.UTF8.GetBytes(payload));

        const string updateSql = """
            UPDATE outbox
            SET sent_at = now(),
                attempts = attempts + 1
            WHERE id = $1
            """;

        await using var updateCommand =
            new NpgsqlCommand(updateSql, connection, transaction);

        updateCommand.Parameters.AddWithValue(eventId);

        await updateCommand.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private async Task<bool> ConsumeAsync(IModel channel, CancellationToken cancellationToken)
    {
        var message = channel.BasicGet(_queue, autoAck: false);

        if (message is null)
            return false;

        using var activity = WorkerTelemetry.Activities.StartActivity(
            "school.created process", ActivityKind.Consumer, ReadParent(message.BasicProperties));
        if (!Guid.TryParse(message.BasicProperties.MessageId, out var eventId) ||
            eventId == Guid.Empty || ReadEvent(message.Body) is not { } school)
        {
            activity?.SetStatus(ActivityStatusCode.Error, "Invalid school event");
            // Do not copy expiration or other delivery options onto the retained message.
            var dead = channel.CreateBasicProperties();
            dead.MessageId = message.BasicProperties.MessageId;
            PublishConfirmed(channel, _queue + ".dead", dead, message.Body);
            channel.BasicAck(message.DeliveryTag, multiple: false);
            _logger.LogWarning("Invalid school event routed to {Queue}.dead", _queue);
            return true;
        }

        activity?.SetTag("messaging.message.id", eventId.ToString());
        // Idempotency: qayta yetkazilgan event unique PK orqali ajratiladi.
        const string sql = """
            WITH inserted AS (
                INSERT INTO processed_events (id, payload)
                VALUES ($1, CAST($2 AS jsonb))
                ON CONFLICT DO NOTHING
                RETURNING id
            )
            INSERT INTO notification_outbox (id)
            SELECT id FROM inserted
            ON CONFLICT DO NOTHING
            """;

        await using var command = _dataSource.CreateCommand(sql);

        command.Parameters.AddWithValue(eventId);
        command.Parameters.AddWithValue(JsonSerializer.Serialize(school));

        await command.ExecuteNonQueryAsync(cancellationToken);

        // ACK DB amali muvaffaqiyatli tugagandan keyin yuboriladi.
        channel.BasicAck(message.DeliveryTag, multiple: false);
        return true;
    }

    internal static SchoolCreated? ReadEvent(ReadOnlyMemory<byte> body)
    {
        try
        {
            var school = JsonSerializer.Deserialize<SchoolCreated>(body.Span);
            return school is not null && school.Id != Guid.Empty &&
                   !string.IsNullOrWhiteSpace(school.Name) && !school.Name.Contains('\0') &&
                   !string.IsNullOrWhiteSpace(school.Region) && !school.Region.Contains('\0')
                ? school : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static ActivityContext ReadParent(IBasicProperties properties)
    {
        if (properties.Headers?.TryGetValue("traceparent", out var value) == true &&
            value is byte[] bytes &&
            ActivityContext.TryParse(Encoding.UTF8.GetString(bytes), null, isRemote: true, out var parent))
            return parent;
        return default;
    }

    private static void PublishConfirmed(IModel channel, string queue, IBasicProperties properties,
        ReadOnlyMemory<byte> body)
    {
        // One in-flight publish per channel. The broker returns unroutable messages before confirming them.
        var returned = false;
        void OnReturn(object? sender, BasicReturnEventArgs args) => Volatile.Write(ref returned, true);

        properties.Persistent = true;
        channel.BasicReturn += OnReturn;
        try
        {
            channel.BasicPublish("", queue, mandatory: true, properties, body);
            channel.WaitForConfirmsOrDie(TimeSpan.FromSeconds(5));
            if (Volatile.Read(ref returned))
                throw new InvalidOperationException("RabbitMQ returned an unroutable message.");
        }
        finally
        {
            channel.BasicReturn -= OnReturn;
        }
    }
}
