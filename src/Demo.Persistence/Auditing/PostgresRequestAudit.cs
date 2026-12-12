using Demo.Application.Common;
using Npgsql;

namespace Demo.Persistence.Auditing;

public sealed class PostgresRequestAudit : IRequestAudit
{
    private readonly NpgsqlDataSource _dataSource;

    public PostgresRequestAudit(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task WriteAsync(RequestAudit entry, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO request_audit (actor, method, route, status_code, trace_id)
            VALUES ($1, $2, $3, $4, $5)
            """;

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Text, Value = (object?)entry.Actor ?? DBNull.Value });
        command.Parameters.AddWithValue(entry.Method);
        command.Parameters.AddWithValue(entry.Route);
        command.Parameters.AddWithValue(entry.StatusCode);
        command.Parameters.AddWithValue(entry.TraceId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
