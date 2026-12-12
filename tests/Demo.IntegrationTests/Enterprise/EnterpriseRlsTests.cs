using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Demo.IntegrationTests.Enterprise;

public sealed class EnterpriseRlsTests
{
    [Fact]
    public async Task RlsFiltersUnscopedQueriesAndResetsAfterCommit()
    {
        await using var database = new PostgreSqlBuilder().WithImage("postgres:16").Build();
        await database.StartAsync();
        await using var source = NpgsqlDataSource.Create(database.GetConnectionString());
        foreach (var file in new[] {"005_enterprise.sql","006_enterprise_rls.sql"})
        {
            await using var migration = source.CreateCommand(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory,file)));
            await migration.ExecuteNonQueryAsync();
        }
        var a=Guid.NewGuid();var b=Guid.NewGuid();
        await using(var seed=source.CreateCommand("INSERT INTO enterprise.tenant(id,name) VALUES(@a,'A'),(@b,'B')"))
        {
            seed.Parameters.AddWithValue("a",a);seed.Parameters.AddWithValue("b",b);
            await seed.ExecuteNonQueryAsync();
        }
        await using var connection=await source.OpenConnectionAsync();
        await using(var role=new NpgsqlCommand("SET ROLE enterprise_api",connection))
            await role.ExecuteNonQueryAsync();
        await using(var transaction=await connection.BeginTransactionAsync())
        {
            await using var scope=new NpgsqlCommand("SELECT set_config('enterprise.tenant_id',@a,true)",connection,transaction);
            scope.Parameters.AddWithValue("a",a.ToString());
            await scope.ExecuteScalarAsync();
            await using var select=new NpgsqlCommand("SELECT id FROM enterprise.tenant",connection,transaction);
            await using(var rows=await select.ExecuteReaderAsync())
            {
                Assert.True(await rows.ReadAsync());Assert.Equal(a,rows.GetGuid(0));
                Assert.False(await rows.ReadAsync());
            }
            await transaction.CommitAsync();
        }
        await using var unscoped=new NpgsqlCommand("SELECT count(*) FROM enterprise.tenant",connection);
        Assert.Equal(0L,await unscoped.ExecuteScalarAsync());
        await using var reset=new NpgsqlCommand("RESET ROLE",connection);
        await reset.ExecuteNonQueryAsync();
    }
}
