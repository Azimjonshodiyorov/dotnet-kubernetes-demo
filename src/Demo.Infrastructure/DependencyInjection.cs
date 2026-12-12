using Demo.Application;
using Demo.Application.Features.Schools;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Demo.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure<TRepository, TCreator>(
        this IServiceCollection services,
        string? redisConnection, string keyPrefix)
        where TRepository : class, ISchoolRepository
        where TCreator : class, IIdempotentSchoolCreator
    {
        if (string.IsNullOrWhiteSpace(redisConnection))
        {
            return services;
        }

        var options = ConfigurationOptions.Parse(redisConnection);
        options.AbortOnConnectFail = false;

        services.AddSingleton<IConnectionMultiplexer>(_ =>
            ConnectionMultiplexer.Connect(options));

        services.AddScoped(provider =>
            new CachedSchools(
                provider.GetRequiredService<TRepository>(),
                provider.GetRequiredService<IConnectionMultiplexer>(), keyPrefix));
        services.AddScoped<ISchoolRepository>(provider => provider.GetRequiredService<CachedSchools>());
        services.AddScoped<IIdempotentSchoolCreator>(provider =>
            new CacheInvalidatingSchoolCreator(provider.GetRequiredService<TCreator>(),
                provider.GetRequiredService<CachedSchools>()));

        return services;
    }
}
