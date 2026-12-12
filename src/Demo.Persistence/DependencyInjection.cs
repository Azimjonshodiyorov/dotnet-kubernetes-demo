using Demo.Application;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Demo.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
        services.AddScoped<PostgresSchools>();
        services.AddScoped<ISchoolRepository>(provider =>
            provider.GetRequiredService<PostgresSchools>());

        return services;
    }
}
