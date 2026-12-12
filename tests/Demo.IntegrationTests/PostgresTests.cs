using Npgsql;
using Xunit;

namespace Demo.IntegrationTests;

public sealed class PostgresTests
{
    [Fact]
    public async Task DatabaseResponds()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("DEMO_TEST_POSTGRES")
            ?? throw new InvalidOperationException("Set DEMO_TEST_POSTGRES to a test database.");

        await using var dataSource = NpgsqlDataSource.Create(connectionString);
        await using var command = dataSource.CreateCommand("SELECT 1");

        var result = await command.ExecuteScalarAsync();

        Assert.Equal(1, result);
    }
}
