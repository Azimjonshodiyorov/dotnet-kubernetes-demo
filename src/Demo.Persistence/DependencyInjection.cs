using Demo.Application.Features.Enterprise;
using Demo.Persistence.Features.Enterprise;
using Demo.Persistence.Transactions;
using Demo.Application.Common;
using Demo.Persistence.Auditing;
using Demo.Application.Features.Schools;
using Demo.Persistence.Contexts;
using Demo.Persistence.Queries;
using Microsoft.EntityFrameworkCore;
using Demo.Application;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Demo.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        string connectionString, string? enterpriseConnection = null, bool requireEnterpriseRls = false)
    {
        services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
        services.AddScoped<PostgresSchools>();
        services.AddKeyedSingleton<NpgsqlDataSource>("enterprise", (_,_) =>
            NpgsqlDataSource.Create(enterpriseConnection ?? connectionString));
        services.AddScoped<IEnterpriseStore>(provider => new EnterpriseStore(
            provider.GetRequiredKeyedService<NpgsqlDataSource>("enterprise"),requireEnterpriseRls));
        services.AddScoped<IdempotentSchoolCreator>();
        services.AddScoped<IIdempotentSchoolCreator>(provider =>
            provider.GetRequiredService<IdempotentSchoolCreator>());
        services.AddScoped<IRequestAudit, PostgresRequestAudit>();
        services.AddScoped<ISchoolReadService, SchoolReadService>();
        services.AddDbContext<DemoDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<ISchoolRepository>(provider =>
            provider.GetRequiredService<PostgresSchools>());

        return services;
    }
}
