using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Npgsql;

namespace Demo.Worker.Services;

public sealed class AnalyticsWorker(NpgsqlDataSource db, IHttpClientFactory clients,
    ILogger<AnalyticsWorker> logger) : BackgroundService
{
    private const int BatchSize = 500;

    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                if (await FlushAsync(token) == BatchSize)
                    continue;
                await Task.Delay(TimeSpan.FromSeconds(3), token);
            }
            catch (Exception error) when (!token.IsCancellationRequested)
            {
                logger.LogWarning("Analytics batch retained for retry after {ErrorType}", error.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(15), token);
            }
        }
    }

    private async Task<int> FlushAsync(CancellationToken token)
    {
        // A concurrent worker can repeat a batch. ClickHouse deduplicates by school id.
        var ids = new List<Guid>();
        var rows = new StringBuilder("INSERT INTO school_catalog FORMAT JSONEachRow\n");
        await using var cmd = db.CreateCommand("""
            SELECT s.id, s.region FROM analytics_pending q JOIN schools s ON s.id=q.school_id
            ORDER BY q.queued_at, q.school_id LIMIT $1
            """);
        cmd.Parameters.AddWithValue(BatchSize);
        await using (var reader = await cmd.ExecuteReaderAsync(token))
        {
            while (await reader.ReadAsync(token))
            {
                var id = reader.GetGuid(0);
                ids.Add(id);
                rows.AppendLine(JsonSerializer.Serialize(new { id, region = reader.GetString(1) }));
            }
        }
        if (ids.Count == 0)
            return 0;

        using var activity = WorkerTelemetry.Activities.StartActivity("analytics flush", ActivityKind.Client);
        activity?.SetTag("db.operation.batch.size", ids.Count);
        using var client = clients.CreateClient("analytics");
        using var body = new StringContent(rows.ToString(), Encoding.UTF8, "text/plain");
        using var result = await client.PostAsync("?wait_end_of_query=1", body, token);
        result.EnsureSuccessStatusCode();
        // The INSERT has no result set. Preserve pending rows if a proxy returns an HTML error page.
        if (!string.IsNullOrWhiteSpace(await result.Content.ReadAsStringAsync(token)))
            throw new InvalidDataException("Unexpected ClickHouse response to INSERT.");

        await using var ack = db.CreateCommand("DELETE FROM analytics_pending WHERE school_id = ANY($1)");
        ack.Parameters.AddWithValue(ids.ToArray());
        await ack.ExecuteNonQueryAsync(token);
        return ids.Count;
    }
}
