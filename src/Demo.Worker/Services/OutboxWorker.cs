using System.Text;
using Npgsql;
using RabbitMQ.Client;

namespace Demo.Worker.Services;

public sealed class OutboxWorker : BackgroundService
{
    private const string QueueName = "demo.school.created";

    private readonly NpgsqlDataSource _dataSource;
    private readonly ConnectionFactory _connectionFactory;
    private readonly ILogger<OutboxWorker> _logger;

    public OutboxWorker(
        NpgsqlDataSource dataSource,
        ConnectionFactory connectionFactory,
        ILogger<OutboxWorker> logger)
    {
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

                channel.QueueDeclare(QueueName + ".dead", true, false, false, null);
                channel.QueueDeclare(QueueName, true, false, false, null);
                channel.ConfirmSelect();

                while (!stoppingToken.IsCancellationRequested)
                {
                    await PublishAsync(channel, stoppingToken);
                    await ConsumeAsync(channel, stoppingToken);

                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Outbox worker reconnecting.");

                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task PublishAsync(IModel channel, CancellationToken cancellationToken)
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
            {
                await reader.CloseAsync();
                await transaction.CommitAsync(cancellationToken);

                return;
            }

            eventId = reader.GetGuid(0);
            payload = reader.GetString(1);
        }

        var properties = channel.CreateBasicProperties();
        properties.Persistent = true;
        properties.MessageId = eventId.ToString();

        channel.BasicPublish(
            exchange: "",
            routingKey: QueueName,
            mandatory: false,
            basicProperties: properties,
            body: Encoding.UTF8.GetBytes(payload));

        channel.WaitForConfirmsOrDie(TimeSpan.FromSeconds(5));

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
    }

    private async Task ConsumeAsync(IModel channel, CancellationToken cancellationToken)
    {
        var message = channel.BasicGet(QueueName, autoAck: false);

        if (message is null)
        {
            return;
        }

        if (!Guid.TryParse(message.BasicProperties.MessageId, out var eventId))
        {
            channel.BasicPublish("", QueueName + ".dead", false, message.BasicProperties, message.Body);
            channel.WaitForConfirmsOrDie(TimeSpan.FromSeconds(5));
            channel.BasicAck(message.DeliveryTag, multiple: false);

            return;
        }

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
        command.Parameters.AddWithValue(Encoding.UTF8.GetString(message.Body.Span));

        await command.ExecuteNonQueryAsync(cancellationToken);

        // ACK DB amali muvaffaqiyatli tugagandan keyin yuboriladi.
        channel.BasicAck(message.DeliveryTag, multiple: false);
    }
}
