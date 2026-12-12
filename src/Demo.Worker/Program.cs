using Demo.Infrastructure.Http;
using Demo.Worker;
using Demo.Worker.Services;
using Demo.Worker.Services.Enterprise;
using Npgsql;
using RabbitMQ.Client;

var builder = Host.CreateApplicationBuilder(args);
var configuration = builder.Configuration;
var services = builder.Services;

var postgres = configuration.GetConnectionString("Postgres");
if (string.IsNullOrWhiteSpace(postgres))
    throw new InvalidOperationException("Postgres connection is required.");

if (!Uri.TryCreate(configuration["RabbitMQ:Uri"], UriKind.Absolute, out var broker) ||
    broker.Scheme is not ("amqp" or "amqps"))
    throw new InvalidOperationException("RabbitMQ:Uri must be an AMQP(S) URI.");

services.AddSingleton(_ => NpgsqlDataSource.Create(postgres));
services.AddSingleton(new ConnectionFactory { Uri = broker, AutomaticRecoveryEnabled = false });
services.AddHostedService<OutboxWorker>();

if (services.AddAnalyticsClient(configuration))
    services.AddHostedService<AnalyticsWorker>();

if (configuration.GetValue<bool>("Enterprise:JobsEnabled"))
{
    var jobsConnection = configuration.GetConnectionString("EnterpriseJobs");
    if (string.IsNullOrWhiteSpace(jobsConnection))
    {
        if (!builder.Environment.IsDevelopment())
            throw new InvalidOperationException("A separate EnterpriseJobs database connection is required.");
        jobsConnection = postgres;
    }

    services.AddKeyedSingleton<NpgsqlDataSource>("enterprise-jobs", (_, _) =>
        NpgsqlDataSource.Create(jobsConnection));
    services.AddHostedService<EnterpriseJobs>();
}

if (configuration.GetValue<bool>("Notifications:Enabled"))
    services.AddNotificationDelivery(configuration);

if (!string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
    services.AddWorkerTelemetry();

using var host = builder.Build();
await host.RunAsync();
