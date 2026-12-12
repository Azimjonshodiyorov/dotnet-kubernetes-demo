using Dapper;
using Demo.Application.Features.Schools;
using Demo.Domain;
using Npgsql;

namespace Demo.Persistence.Queries;

public sealed class SchoolReadService : ISchoolReadService
{
    private readonly NpgsqlDataSource _dataSource;

    public SchoolReadService(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<SchoolPage> QueryAsync(
        SchoolQuery query,
        CancellationToken cancellationToken)
    {
        var page = Math.Clamp(query.Page, 1, 10000);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var search = query.Search?.Trim();
        var pattern = string.IsNullOrEmpty(search) ? null :
            "%" + search.Replace("!", "!!").Replace("%", "!%").Replace("_", "!_") + "%";

        // SQL identifier faqat allowlist orqali tanlanadi; input SQLga qo'shilmaydi.
        var direction = query.Descending ? "DESC" : "ASC";
        var sql = $"""
            SELECT id, name, region
            FROM schools
            WHERE (CAST(@Search AS text) IS NULL
                OR name ILIKE @Search ESCAPE '!' OR region ILIKE @Search ESCAPE '!')
            ORDER BY name {direction}, id {direction}
            LIMIT @Take OFFSET @Skip
            """;

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);

        var rows = (await connection.QueryAsync<School>(
            new CommandDefinition(
                sql,
                new
                {
                    Search = pattern,
                    Take = pageSize + 1,
                    Skip = (page - 1) * pageSize
                },
                cancellationToken: cancellationToken))).ToList();

        return new SchoolPage(rows.Take(pageSize).ToArray(), page, pageSize, rows.Count > pageSize);
    }
}
