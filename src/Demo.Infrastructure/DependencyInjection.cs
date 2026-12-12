using Demo.Application;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Demo.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure<TRepository>(
        this IServiceCollection services,
        string? redisConnection)
        where TRepository : class, ISchoolRepository
    {
        if (string.IsNullOrWhiteSpace(redisConnection))
        {
            return services;
        }

        var options = ConfigurationOptions.Parse(redisConnection);
        options.AbortOnConnectFail = false;

        services.AddSingleton<IConnectionMultiplexer>(_ =>
            ConnectionMultiplexer.Connect(options));

        services.AddScoped<ISchoolRepository>(provider =>
            new CachedSchools(
                provider.GetRequiredService<TRepository>(),
                provider.GetRequiredService<IConnectionMultiplexer>()));

        return services;
    }
}
