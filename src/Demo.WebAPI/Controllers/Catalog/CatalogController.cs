using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Text.Json;
using ModelContextProtocol.Server;
using Demo.WebAPI.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace Demo.WebAPI.Controllers;

public sealed record SearchInput(string? Text, string? Tag, float[]? Embedding);
public sealed record Answer(string Question, string Response);

public sealed class CatalogQueries(NpgsqlDataSource db)
{
    public async Task<List<Answer>> Search(SearchInput input, CancellationToken token)
    {
        var vector = input.Embedding;
        if (vector is not null && (vector.Length != 768 || !vector.All(float.IsFinite) || vector.All(x => x == 0)))
            throw new ArgumentException("Expected 768 finite values with nonzero norm.");
        if (input.Text?.Length > 300 || input.Tag?.Length > 64 ||
            (vector is null && string.IsNullOrWhiteSpace(input.Text)))
            throw new ArgumentException("Supply a query up to 300 characters or a vector. Tag limit is 64.");

        var sql = vector is null
            ? """
              SELECT question,answer FROM knowledge
              WHERE to_tsvector('simple',question) @@ plainto_tsquery('simple',$1)
              AND ($2 = '' OR tags @> ARRAY[$2]) ORDER BY id LIMIT 5
              """
            : """
              SELECT question,answer FROM knowledge WHERE embedding IS NOT NULL
              AND ($2 = '' OR tags @> ARRAY[$2])
              ORDER BY embedding <=> $1::vector LIMIT 5
              """;
        await using var cmd = db.CreateCommand(sql);
        cmd.Parameters.AddWithValue(vector is null ? input.Text!.Trim() : JsonSerializer.Serialize(vector));
        cmd.Parameters.AddWithValue(input.Tag?.Trim() ?? "");
        await using var reader = await cmd.ExecuteReaderAsync(token);
        var answers = new List<Answer>();
        while (await reader.ReadAsync(token))
            answers.Add(new(reader.GetString(0), reader.GetString(1)));
        return answers;
    }

    [McpServerTool(Name = "catalog_help", ReadOnly = true)]
    public Task<List<Answer>> Help(string text, CancellationToken token) =>
        Search(new(text, null, null), token);
}

[ApiController, Route("api/catalog")]
[Authorize(Policy = IdentityExtensions.ReadSchools)]
public sealed class CatalogController(CatalogQueries queries, NpgsqlDataSource db,
    IHttpClientFactory clients, IConfiguration config) : ControllerBase
{
    [HttpPost("search")]
    public async Task<IActionResult> Search(SearchInput input, CancellationToken token)
    {
        try { return Ok(await queries.Search(input, token)); }
        catch (ArgumentException error) { return BadRequest(new { error = error.Message }); }
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications(CancellationToken token)
    {
        await using var cmd = db.CreateCommand("""
            SELECT id,name,region,processed_at FROM catalog_notifications
            ORDER BY processed_at DESC,id LIMIT 10
            """);
        await using var reader = await cmd.ExecuteReaderAsync(token);
        var items = new List<object>();
        while (await reader.ReadAsync(token))
            items.Add(new { id = reader.GetGuid(0), name = reader.GetString(1),
                region = reader.GetString(2), time = reader.GetDateTime(3) });
        return Ok(items);
    }

    [HttpGet("regions")]
    public async Task<IActionResult> Regions(CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(config["Analytics:Url"])) return StatusCode(503);
        using var client = clients.CreateClient("analytics");
        using var sql = new StringContent("""
            SELECT region, count() AS total FROM school_catalog FINAL
            GROUP BY region ORDER BY total DESC, region LIMIT 100 FORMAT JSON
            """);
        try
        {
            using var result = await client.PostAsync("?readonly=1", sql, token);
            result.EnsureSuccessStatusCode();
            var report = await result.Content.ReadFromJsonAsync<JsonElement>(token);
            return Ok(report.GetProperty("data"));
        }
        catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException && !token.IsCancellationRequested)
        {
            return Problem(statusCode: 503, title: "Analytics temporarily unavailable");
        }
    }
}
