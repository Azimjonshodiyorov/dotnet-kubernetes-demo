using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Demo.Infrastructure.Http;

public static class AnalyticsClientExtensions
{
    public static bool AddAnalyticsClient(this IServiceCollection services, IConfiguration configuration)
    {
        var url = configuration["Analytics:Url"];
        if (string.IsNullOrWhiteSpace(url))
            return false;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var address) ||
            address.Scheme is not ("http" or "https") || address.UserInfo.Length != 0 ||
            address.Query.Length != 0 || address.Fragment.Length != 0)
            throw new InvalidOperationException("Analytics:Url must be an HTTP(S) address without embedded credentials or query parameters.");

        services.AddHttpClient("analytics", client =>
        {
            client.BaseAddress = address;
            client.Timeout = TimeSpan.FromSeconds(8);
            client.DefaultRequestHeaders.Add("X-ClickHouse-User", configuration["Analytics:User"] ?? "catalog");
            if (configuration["Analytics:Password"] is { Length: > 0 } password)
                client.DefaultRequestHeaders.Add("X-ClickHouse-Key", password);
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            // Redirects must never forward ClickHouse credentials to another host.
            AllowAutoRedirect = false
        });

        return true;
    }
}
