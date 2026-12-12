using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace Demo.WebAPI.HealthChecks;

public sealed class DatabaseHealth : IHealthCheck
{
    private readonly NpgsqlDataSource _dataSource;

    public DatabaseHealth(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Readiness uchun DB ulanishi va kerakli jadval mavjudligini tekshiramiz.
            await using var command =
                _dataSource.CreateCommand("SELECT 1 FROM schools LIMIT 1");

            await command.ExecuteScalarAsync(cancellationToken);

            return HealthCheckResult.Healthy();
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy("Database unavailable", exception);
        }
    }
}
