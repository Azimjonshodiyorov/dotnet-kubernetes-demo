using System.Text;
using System.Text.Json;
using Npgsql;

namespace Demo.Worker.Services;

public sealed class AnalyticsWorker(NpgsqlDataSource db, IHttpClientFactory clients,
    ILogger<AnalyticsWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                if (await Flush(token) == 500) continue;
                await Task.Delay(3000, token);
            }
            catch (Exception error) when (!token.IsCancellationRequested)
            {
                logger.LogWarning(error, "Analytics batch retained for retry");
                await Task.Delay(15000, token);
            }
        }
    }

    private async Task<int> Flush(CancellationToken token)
    {
        // A concurrent worker can repeat a batch. ClickHouse deduplicates by school id.
        var ids = new List<Guid>();
        var rows = new StringBuilder("INSERT INTO school_catalog FORMAT JSONEachRow\n");
        await using var cmd = db.CreateCommand("""
            SELECT s.id, s.region FROM analytics_pending q JOIN schools s ON s.id=q.school_id
            ORDER BY q.queued_at, q.school_id LIMIT 500
            """);
        await using (var reader = await cmd.ExecuteReaderAsync(token))
        {
            while (await reader.ReadAsync(token))
            {
                var id = reader.GetGuid(0);
                ids.Add(id);
                rows.AppendLine(JsonSerializer.Serialize(new { id, region = reader.GetString(1) }));
            }
        }
        if (ids.Count == 0) return 0;

        using var client = clients.CreateClient("analytics");
        using var body = new StringContent(rows.ToString(), Encoding.UTF8, "text/plain");
        using var result = await client.PostAsync("?wait_end_of_query=1", body, token);
        result.EnsureSuccessStatusCode();
        await using var ack = db.CreateCommand("DELETE FROM analytics_pending WHERE school_id = ANY($1)");
        ack.Parameters.AddWithValue(ids.ToArray());
        await ack.ExecuteNonQueryAsync(token);
        return ids.Count;
    }
}
