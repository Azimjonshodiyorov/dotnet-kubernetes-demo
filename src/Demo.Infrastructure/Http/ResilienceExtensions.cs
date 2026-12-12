using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;

namespace Demo.Infrastructure.Http;

public static class ResilienceExtensions
{
    public static IHttpClientBuilder AddExternalReadClient(
        this IServiceCollection services,
        Uri baseAddress)
    {
        var builder = services.AddHttpClient(
            "ExternalRead",
            client => client.BaseAddress = baseAddress);

        builder.AddStandardResilienceHandler(options =>
        {
            // POST kabi unsafe metodlarni qayta yuborish duplicate yaratishi mumkin.
            options.Retry.DisableForUnsafeHttpMethods();
            options.Retry.MaxRetryAttempts = 2;
            options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(3);
            options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(12);
        });

        return builder;
    }
}
