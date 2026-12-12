using Amazon;
using Amazon.S3;
using Demo.Application.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Demo.Infrastructure.Storage;

public static class ObjectStorageExtensions
{
    public static IServiceCollection AddObjectStorage(
        this IServiceCollection services, IConfiguration configuration, bool isDevelopment)
    {
        var bucket = configuration["Storage:Bucket"]?.Trim();
        if (string.IsNullOrWhiteSpace(bucket))
            return services;

        var endpoint = configuration["Storage:Endpoint"];
        var region = configuration["Storage:Region"];
        var accessKey = configuration["Storage:AccessKey"];
        var secretKey = configuration["Storage:SecretKey"];

        if (string.IsNullOrWhiteSpace(endpoint))
        {
            if (!string.IsNullOrWhiteSpace(accessKey) || !string.IsNullOrWhiteSpace(secretKey))
                throw new InvalidOperationException("Storage keys require an explicit endpoint. For AWS use the SDK credential chain.");

            services.AddSingleton<IAmazonS3>(_ => string.IsNullOrWhiteSpace(region)
                ? new AmazonS3Client()
                : new AmazonS3Client(RegionEndpoint.GetBySystemName(region)));
        }
        else
        {
            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
                !(uri.Scheme == Uri.UriSchemeHttps || (isDevelopment && uri.Scheme == Uri.UriSchemeHttp)) ||
                uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0 ||
                uri.AbsolutePath != "/")
                throw new InvalidOperationException("Storage:Endpoint must be an HTTPS origin (HTTP allowed in Development).");

            if (string.IsNullOrWhiteSpace(accessKey) || string.IsNullOrWhiteSpace(secretKey))
                throw new InvalidOperationException("Storage:AccessKey and Storage:SecretKey are required for a custom endpoint.");

            services.AddSingleton<IAmazonS3>(_ => new AmazonS3Client(accessKey, secretKey, new AmazonS3Config
            {
                ServiceURL = uri.GetLeftPart(UriPartial.Authority),
                ForcePathStyle = true,
                AuthenticationRegion = string.IsNullOrWhiteSpace(region) ? "us-east-1" : region
            }));
        }

        return services.AddSingleton<IObjectStorage>(provider =>
            new S3ObjectStorage(provider.GetRequiredService<IAmazonS3>(), bucket));
    }
}
