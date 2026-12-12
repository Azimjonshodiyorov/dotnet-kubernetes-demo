using Xunit;
using Npgsql;
public class PostgresTests {
 [Fact] public async Task DatabaseResponds(){
 var cs=Environment.GetEnvironmentVariable("DEMO_TEST_POSTGRES") ?? throw new InvalidOperationException("Set DEMO_TEST_POSTGRES to a test database");
 await using var db=NpgsqlDataSource.Create(cs);
 await using var cmd=db.CreateCommand("SELECT 1");
 Assert.Equal(1,await cmd.ExecuteScalarAsync());
 }
}
