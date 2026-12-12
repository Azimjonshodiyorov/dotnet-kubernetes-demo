using Demo.Application.Common;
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
                await DispatchAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                // Never log provider URL or credentials.
                _logger.LogWarning("Notification dispatch failed: {Type}", exception.GetType().Name);
            }

            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }

    private async Task DispatchAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        const string selectSql = """
            SELECT id FROM notification_outbox
            WHERE sent_at IS NULL AND attempts < 5 AND next_attempt_at <= now()
            ORDER BY next_attempt_at, id
            LIMIT 1 FOR UPDATE SKIP LOCKED
            """;

        await using var select = new NpgsqlCommand(selectSql, connection, transaction);
        if (await select.ExecuteScalarAsync(cancellationToken) is not Guid id)
        {
            return;
        }

        var sent = false;

        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));

            foreach (var sender in _senders)
            {
                await sender.SendAsync("A school event was processed.", timeout.Token);
            }

            sent = true;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("Provider delivery failed: {Type}", exception.GetType().Name);
        }

        const string updateSql = """
            UPDATE notification_outbox
            SET attempts = attempts + 1,
                sent_at = CASE WHEN $2 THEN now() ELSE NULL END,
                next_attempt_at = now() + make_interval(secs => (30 * power(2, attempts))::int)
            WHERE id = $1
            """;

        await using var update = new NpgsqlCommand(updateSql, connection, transaction);
        update.Parameters.AddWithValue(id);
        update.Parameters.AddWithValue(sent);
        await update.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
