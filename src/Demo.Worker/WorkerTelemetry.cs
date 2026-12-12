using System.Diagnostics;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Demo.Worker;

internal static class WorkerTelemetry
{
    internal static readonly ActivitySource Activities = new("Demo.Worker");

    internal static void AddWorkerTelemetry(this IServiceCollection services)
    {
        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("demo-worker"))
            .WithTracing(tracing => tracing.AddSource(Activities.Name).AddOtlpExporter())
            .WithLogging(logging => logging.AddOtlpExporter());
    }
}
