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
builder.Services.AddHttpClient("analytics", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Analytics:Url"]!);
    client.DefaultRequestHeaders.Add("X-ClickHouse-User", "catalog");
    client.DefaultRequestHeaders.Add("X-ClickHouse-Key", builder.Configuration["Analytics:Password"]);
    client.Timeout = TimeSpan.FromSeconds(8);
});
if (!string.IsNullOrWhiteSpace(builder.Configuration["Analytics:Url"]))
    builder.Services.AddHostedService<AnalyticsWorker>();

await builder.Build().RunAsync();
