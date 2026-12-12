using System.Text.Json;
using Demo.Application;
using Demo.Domain;
using Npgsql;

namespace Demo.Persistence;

public sealed class PostgresSchools : ISchoolRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public PostgresSchools(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<IReadOnlyList<School>> List(
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id, name, region
            FROM schools
            ORDER BY name, id
            """;

        await using var command = _dataSource.CreateCommand(sql);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var schools = new List<School>();

        while (await reader.ReadAsync(cancellationToken))
        {
            schools.Add(new School(
                reader.GetGuid(0),
                reader.GetString(1),
                reader.GetString(2)));
        }

        return schools;
    }

    public async Task Add(School school, CancellationToken cancellationToken)
    {
        // Maktab va Outbox hodisasi bir transactionda saqlanadi.
        await using var connection =
            await _dataSource.OpenConnectionAsync(cancellationToken);

        await using var transaction =
            await connection.BeginTransactionAsync(cancellationToken);

        await InsertWithEventAsync(connection, transaction, school, JsonSerializer.Serialize(school), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    internal static async Task InsertWithEventAsync(NpgsqlConnection connection, NpgsqlTransaction transaction,
        School school, string json, CancellationToken cancellationToken)
    {
        const string insertSchoolSql = """
            INSERT INTO schools (id, name, region)
            VALUES ($1, $2, $3)
            """;

        await using var schoolCommand =
            new NpgsqlCommand(insertSchoolSql, connection, transaction);

        schoolCommand.Parameters.AddWithValue(school.Id);
        schoolCommand.Parameters.AddWithValue(school.Name);
        schoolCommand.Parameters.AddWithValue(school.Region);

        await schoolCommand.ExecuteNonQueryAsync(cancellationToken);

        const string insertOutboxSql = """
            INSERT INTO outbox (id, payload)
            VALUES ($1, CAST($2 AS jsonb))
            """;

        await using var outboxCommand =
            new NpgsqlCommand(insertOutboxSql, connection, transaction);

        outboxCommand.Parameters.AddWithValue(Guid.NewGuid());
        outboxCommand.Parameters.AddWithValue(json);

        await outboxCommand.ExecuteNonQueryAsync(cancellationToken);
    }
}
