using Demo.Application.Common;
using Demo.Infrastructure.Notifications;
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
if (builder.Configuration.GetValue<bool>("Enterprise:JobsEnabled"))
{
    var jobsConnection = builder.Configuration.GetConnectionString("EnterpriseJobs");
    if (!builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(jobsConnection))
        throw new InvalidOperationException("A separate EnterpriseJobs database connection is required.");
    builder.Services.AddKeyedSingleton<NpgsqlDataSource>("enterprise-jobs", (_,_) =>
        NpgsqlDataSource.Create(jobsConnection ?? postgres));
    builder.Services.AddHostedService<Demo.Worker.Services.Enterprise.EnterpriseJobs>();
}
builder.Services.AddHttpClient("analytics", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Analytics:Url"]!);
    client.DefaultRequestHeaders.Add("X-ClickHouse-User", "catalog");
    client.DefaultRequestHeaders.Add("X-ClickHouse-Key", builder.Configuration["Analytics:Password"]);
    client.Timeout = TimeSpan.FromSeconds(8);
});
if (!string.IsNullOrWhiteSpace(builder.Configuration["Analytics:Url"]))
    builder.Services.AddHostedService<AnalyticsWorker>();

// Providers are disabled unless an operator explicitly enables them.
if (builder.Configuration.GetValue<bool>("Notifications:Enabled"))
{
    var token = builder.Configuration["Telegram:Token"];
    var chatId = builder.Configuration["Telegram:ChatId"];

    if (!string.IsNullOrWhiteSpace(token) && !string.IsNullOrWhiteSpace(chatId))
    {
        builder.Services.AddSingleton<INotificationSender>(_ =>
            new TelegramSender(
                new HttpClient { BaseAddress = new Uri("https://api.telegram.org/") },
                token,
                chatId));
    }

    var smtpHost = builder.Configuration["Smtp:Host"];

    if (!string.IsNullOrWhiteSpace(smtpHost))
    {
        builder.Services.AddSingleton<INotificationSender>(_ =>
            new EmailSender(
                smtpHost,
                builder.Configuration.GetValue("Smtp:Port", 587),
                builder.Configuration["Smtp:Username"] ?? throw new InvalidOperationException("SMTP username required."),
                builder.Configuration["Smtp:Password"] ?? throw new InvalidOperationException("SMTP password required."),
                builder.Configuration["Smtp:Recipient"] ?? throw new InvalidOperationException("SMTP recipient required.")));
    }

    builder.Services.AddHostedService<NotificationWorker>();
}

await builder.Build().RunAsync();
