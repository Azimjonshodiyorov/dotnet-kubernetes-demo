using Demo.WebAPI.Authorization;
using System.Threading.RateLimiting;
using Demo.Application;
using Demo.Infrastructure;
using Demo.Persistence;
using Demo.WebAPI.Filters;
using Demo.WebAPI.HealthChecks;
using Demo.WebAPI.Middlewares;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OpenTelemetry.Trace;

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
        services.AddInfrastructure<PostgresSchools>(configuration.GetConnectionString("Redis"));
        services.AddDemoIdentity(configuration, environment);
        services.AddOpenApi();
        AddRequestRateLimiter(services);

        services.AddHealthChecks()
            .AddCheck<DatabaseHealth>("postgres", tags: ["ready"]);

        services.AddOpenTelemetry().WithTracing(tracing =>
        {
            tracing.AddAspNetCoreInstrumentation();

            if (!string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            {
                tracing.AddOtlpExporter();
            }
        });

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
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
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
