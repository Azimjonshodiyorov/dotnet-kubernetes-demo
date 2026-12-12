using Demo.Worker.Services;
using Npgsql;
using RabbitMQ.Client;

var builder = Host.CreateApplicationBuilder(args);

var postgres = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("Postgres connection is required.");

var rabbitMqUri = builder.Configuration["RabbitMQ:Uri"]
    ?? throw new InvalidOperationException("RabbitMQ URI is required.");

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(postgres));

builder.Services.AddSingleton(new ConnectionFactory
{
    Uri = new Uri(rabbitMqUri),
    AutomaticRecoveryEnabled = false
});

builder.Services.AddHostedService<OutboxWorker>();

await builder.Build().RunAsync();
