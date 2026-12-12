using System.Security.Cryptography;
using System.Text.Json;
using Demo.Application.Common;
using Demo.Application.Features.Schools;
using Demo.Domain;
using FluentValidation;
using Npgsql;

namespace Demo.Persistence.Transactions;

public sealed class IdempotentSchoolCreator : IIdempotentSchoolCreator
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly IValidator<CreateSchool> _validator;

    public IdempotentSchoolCreator(
        NpgsqlDataSource dataSource,
        IValidator<CreateSchool> validator)
    {
        _dataSource = dataSource;
        _validator = validator;
    }

    public async Task<Result<School>> CreateAsync(
        string actor,
        string key,
        CreateSchool command,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > 128)
        {
            return Result<School>.Failure("validation", "Invalid Idempotency-Key.");
        }

        var validation = await _validator.ValidateAsync(command, cancellationToken);

        if (!validation.IsValid)
        {
            return Result<School>.Failure("validation",
                string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var hash = Convert.ToHexString(SHA256.HashData(
            JsonSerializer.SerializeToUtf8Bytes(command)));

        await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        // Unique key serializes concurrent requests. Business write and stored response
        // share one transaction: a crash cannot commit only one of them.
        const string claimSql = """
            INSERT INTO idempotency_requests
                (actor, operation, request_key, request_hash, expires_at)
            VALUES ($1, 'create-school', $2, $3, now() + interval '24 hours')
            ON CONFLICT DO NOTHING
            """;

        await using var claim = new NpgsqlCommand(claimSql, connection, transaction);
        claim.Parameters.AddWithValue(actor);
        claim.Parameters.AddWithValue(key);
        claim.Parameters.AddWithValue(hash);

        if (await claim.ExecuteNonQueryAsync(cancellationToken) == 0)
        {
            const string existingSql = """
                SELECT request_hash, response_json::text
                FROM idempotency_requests
                WHERE actor = $1 AND operation = 'create-school' AND request_key = $2
                """;

            await using var existing = new NpgsqlCommand(existingSql, connection, transaction);
            existing.Parameters.AddWithValue(actor);
            existing.Parameters.AddWithValue(key);

            await using var reader = await existing.ExecuteReaderAsync(cancellationToken);

            if (!await reader.ReadAsync(cancellationToken) ||
                reader.GetString(0) != hash ||
                reader.IsDBNull(1))
            {
                return Result<School>.Failure("conflict", "Idempotency key already used.");
            }

            var stored = JsonSerializer.Deserialize<School>(reader.GetString(1))!;
            return Result<School>.Success(stored);
        }

        var school = School.Create(command.Name, command.Region);
        var json = JsonSerializer.Serialize(school);

        const string insertSql = """
            INSERT INTO schools (id, name, region) VALUES ($1, $2, $3);
            """;

        await using var insert = new NpgsqlCommand(insertSql, connection, transaction);
        insert.Parameters.AddWithValue(school.Id);
        insert.Parameters.AddWithValue(school.Name);
        insert.Parameters.AddWithValue(school.Region);
        await insert.ExecuteNonQueryAsync(cancellationToken);

        const string outboxSql = """
            INSERT INTO outbox (id, payload) VALUES ($1, CAST($2 AS jsonb))
            """;

        await using var outbox = new NpgsqlCommand(outboxSql, connection, transaction);
        outbox.Parameters.AddWithValue(Guid.NewGuid());
        outbox.Parameters.AddWithValue(json);
        await outbox.ExecuteNonQueryAsync(cancellationToken);

        const string responseSql = """
            UPDATE idempotency_requests
            SET response_json = CAST($3 AS jsonb), status_code = 201
            WHERE actor = $1 AND operation = 'create-school' AND request_key = $2
            """;

        await using var response = new NpgsqlCommand(responseSql, connection, transaction);
        response.Parameters.AddWithValue(actor);
        response.Parameters.AddWithValue(key);
        response.Parameters.AddWithValue(json);
        await response.ExecuteNonQueryAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return Result<School>.Success(school);
    }
}
