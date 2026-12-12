using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Demo.IntegrationTests;

public sealed class PostgresTests
{
    [Fact]
    public async Task DatabaseResponds()
    {
        await using var database = new PostgreSqlBuilder()
            .WithImage("postgres:16")
            .Build();

        await database.StartAsync();

        await using var dataSource =
            NpgsqlDataSource.Create(database.GetConnectionString());

        await using var command = dataSource.CreateCommand("SELECT 1");
        var result = await command.ExecuteScalarAsync();

        Assert.Equal(1, result);
    }
}
