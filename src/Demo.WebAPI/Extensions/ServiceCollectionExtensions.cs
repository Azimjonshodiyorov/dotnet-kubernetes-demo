using Demo.WebAPI.Authorization;
using System.Threading.RateLimiting;
using Demo.Application;
using Demo.Infrastructure;
using Demo.Infrastructure.Http;
using Demo.Infrastructure.Storage;
using Demo.Persistence;
using Demo.Persistence.Transactions;
using Demo.WebAPI.Controllers;
using Demo.WebAPI.Filters;
using Demo.WebAPI.HealthChecks;
using Demo.WebAPI.Middlewares;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OpenTelemetry.Trace;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;

namespace Demo.WebAPI.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDemoServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddControllers(options =>
        {
            options.Filters.Add<ValidationFilter>();
        });

        services.AddProblemDetails();
        services.AddExceptionHandler<ExceptionHandler>();

        services.AddApplication();

        var postgres = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("Postgres connection is required.");

        services.AddPersistence(postgres, configuration.GetConnectionString("Enterprise"),
            requireEnterpriseRls: !environment.IsDevelopment());
        services.AddInfrastructure<PostgresSchools, IdempotentSchoolCreator>(configuration.GetConnectionString("Redis"),
            configuration["Redis:KeyPrefix"] ?? "demo");
        services.AddObjectStorage(configuration, environment.IsDevelopment());
        if (!services.AddAnalyticsClient(configuration))
            services.AddHttpClient();
        services.AddScoped<CatalogQueries>();
        services.AddMcpServer().WithHttpTransport(options => options.Stateless = true)
            .WithTools<CatalogQueries>();
        services.AddDemoIdentity(configuration, environment);
        services.AddOpenApi();
        AddRequestRateLimiter(services);

        services.AddHealthChecks()
            .AddCheck<DatabaseHealth>("postgres", tags: ["ready"]);

        if (!string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            services.AddOpenTelemetry()
                .ConfigureResource(resource => resource.AddService("demo-api"))
                .WithTracing(tracing => tracing.AddAspNetCoreInstrumentation().AddOtlpExporter())
                .WithLogging(logging => logging.AddOtlpExporter());
        }

        return services;
    }

    private static void AddRequestRateLimiter(IServiceCollection services)
    {
        // Bu limit per-process. Cluster-wide quota uchun gateway kerak.
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(
                context => RateLimitPartition.GetFixedWindowLimiter(
                    context.User.FindFirst("sub") is { } subject
                        ? $"user:{subject.Value}"
                        : $"ip:{context.Connection.RemoteIpAddress}",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 120,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));

            options.OnRejected = async (context, cancellationToken) =>
            {
                var response = context.HttpContext.Response;

                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    response.Headers["Retry-After"] =
                        Math.Ceiling(retryAfter.TotalSeconds).ToString(
                            System.Globalization.CultureInfo.InvariantCulture);
                }

                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Too many requests"
                };

                problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;

                await response.WriteAsJsonAsync(
                    problem,
                    options: null,
                    contentType: "application/problem+json",
                    cancellationToken: cancellationToken);
            };
        });
    }
}
