using Demo.Application.Common;
using Demo.Infrastructure.Notifications;

namespace Demo.Worker.Services;

internal static class NotificationRegistration
{
    internal static void AddNotificationDelivery(this IServiceCollection services, IConfiguration configuration)
    {
        var telegram = !string.IsNullOrWhiteSpace(configuration["Telegram:Token"]) ||
                       !string.IsNullOrWhiteSpace(configuration["Telegram:ChatId"]);
        var smtp = !string.IsNullOrWhiteSpace(configuration["Smtp:Host"]);
        if (!telegram && !smtp)
            throw new InvalidOperationException("Notifications require a configured Telegram or SMTP provider.");

        if (telegram)
        {
            var token = Required("Telegram:Token");
            var chatId = Required("Telegram:ChatId");
            // Telegram embeds the secret in the request path. Never log this client's URI.
            services.AddHttpClient("telegram", client => client.BaseAddress = new Uri("https://api.telegram.org/"))
                .RemoveAllLoggers()
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
                {
                    AllowAutoRedirect = false,
                    PooledConnectionLifetime = TimeSpan.FromMinutes(5)
                });
            services.AddSingleton<INotificationSender>(provider =>
                new TelegramSender(provider.GetRequiredService<IHttpClientFactory>().CreateClient("telegram"), token, chatId));
        }

        if (smtp)
        {
            var port = configuration.GetValue("Smtp:Port", 587);
            if (port is < 1 or > 65535)
                throw new InvalidOperationException("Invalid SMTP port.");

            services.AddSingleton<INotificationSender>(new EmailSender(
                Required("Smtp:Host"), port, Required("Smtp:Username"),
                Required("Smtp:Password"), Required("Smtp:Recipient")));
        }

        services.AddHostedService<NotificationWorker>();

        string Required(string key) => !string.IsNullOrWhiteSpace(configuration[key])
            ? configuration[key]!
            : throw new InvalidOperationException($"{key} is required for notification delivery.");
    }
}
