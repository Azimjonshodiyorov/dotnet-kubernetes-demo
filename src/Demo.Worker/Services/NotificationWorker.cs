using System.Diagnostics;
using Demo.Application.Common;
using Demo.Infrastructure.Notifications;
using Npgsql;

namespace Demo.Worker.Services;

// Opt-in notification dispatcher. At-least-once: provider success and DB commit
// cannot be made atomic, so a crash can result in a duplicate notification.
public sealed class NotificationWorker : BackgroundService
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly IEnumerable<INotificationSender> _senders;
    private readonly ILogger<NotificationWorker> _logger;

    public NotificationWorker(
        NpgsqlDataSource dataSource,
        IEnumerable<INotificationSender> senders,
        ILogger<NotificationWorker> logger)
    {
        _dataSource = dataSource;
        _senders = senders;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_senders.Any())
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (await DispatchAsync(stoppingToken))
                    continue;
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                // Never log provider URL or credentials.
                _logger.LogWarning("Notification dispatch failed: {Type}", exception.GetType().Name);
            }

            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }

    private async Task<bool> DispatchAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        const string selectSql = """
            SELECT id, delivered_providers FROM notification_outbox
            WHERE sent_at IS NULL AND attempts < 5 AND next_attempt_at <= now()
            ORDER BY next_attempt_at, id
            LIMIT 1 FOR UPDATE SKIP LOCKED
            """;

        await using var select = new NpgsqlCommand(selectSql, connection, transaction);
        Guid id;
        HashSet<string> delivered;
        await using (var reader = await select.ExecuteReaderAsync(cancellationToken))
        {
            if (!await reader.ReadAsync(cancellationToken))
                return false;

            id = reader.GetGuid(0);
            delivered = new HashSet<string>(reader.GetFieldValue<string[]>(1), StringComparer.Ordinal);
        }

        using var activity = WorkerTelemetry.Activities.StartActivity("notification dispatch");
        activity?.SetTag("messaging.message.id", id.ToString());
        var sent = await DeliverAsync(id, delivered, cancellationToken);
        if (!sent)
            activity?.SetStatus(ActivityStatusCode.Error, "Delivery failed");

        const string updateSql = """
            UPDATE notification_outbox
            SET attempts = attempts + 1,
                sent_at = CASE WHEN $2 THEN now() ELSE NULL END,
                delivered_providers = $3,
                next_attempt_at = now() + make_interval(secs => (30 * power(2, attempts))::int)
            WHERE id = $1
            RETURNING attempts
            """;

        await using var update = new NpgsqlCommand(updateSql, connection, transaction);
        update.Parameters.AddWithValue(id);
        update.Parameters.AddWithValue(sent);
        update.Parameters.AddWithValue(delivered.ToArray());
        var attempts = (int)(await update.ExecuteScalarAsync(cancellationToken))!;
        await transaction.CommitAsync(cancellationToken);
        if (!sent && attempts == 5)
            _logger.LogError("Notification exhausted retries for event {EventId}", id);
        return true;
    }

    internal async Task<bool> DeliverAsync(Guid id, HashSet<string> delivered, CancellationToken cancellationToken)
    {
        var sent = true;
        foreach (var sender in _senders)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var provider = sender switch
            {
                TelegramSender => "telegram",
                EmailSender => "smtp",
                _ => sender.GetType().Name
            };
            if (delivered.Contains(provider))
                continue;

            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(15));
                await sender.SendAsync("A school event was processed.", timeout.Token);
                delivered.Add(provider);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                sent = false;
                _logger.LogWarning("Delivery to {Provider} failed for event {EventId}: {ErrorType}",
                    provider, id, exception.GetType().Name);
            }
        }

        return sent;
    }
}
