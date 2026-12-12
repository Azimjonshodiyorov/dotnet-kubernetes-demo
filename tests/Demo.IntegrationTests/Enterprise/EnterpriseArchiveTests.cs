using System.Net;
using System.Text.Json;
using Demo.Application.Common;
using Demo.Application.Features.Enterprise;
using Demo.Infrastructure.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Demo.IntegrationTests.Enterprise;

public sealed class EnterpriseArchiveTests
{
    [Fact]
    public async Task ArchiveUsesAuthorizedTenantAndFileId()
    {
        var storage = new MemoryStorage();
        var store = new FileStore();
        using var host = Host(store, storage);
        using var client = host.CreateClient();
        var id = Guid.NewGuid();

        using var response = await client.PutAsync($"/api/enterprise/files/{id}/archive", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(id, store.FileId);
        Assert.Equal($"enterprise/10000000-0000-0000-0000-000000000001/files/{id:D}", storage.Key);
        Assert.Equal(new byte[] { 1, 2, 3 }, storage.Content);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.GetProperty("data").GetProperty("archived").GetBoolean());
    }

    [Fact]
    public async Task DisabledArchiveDoesNotReadFileData()
    {
        var store = new FileStore();
        using var host = Host(store);
        using var client = host.CreateClient();
        using var response = await client.PutAsync($"/api/enterprise/files/{Guid.NewGuid()}/archive", null);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Null(store.FileId);
    }

    [Fact]
    public async Task StorageFailureDoesNotExposeProviderDetails()
    {
        using var host = Host(new FileStore(), new MemoryStorage(fail: true));
        using var client = host.CreateClient();
        using var response = await client.PutAsync($"/api/enterprise/files/{Guid.NewGuid()}/archive", null);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.DoesNotContain("internal provider details", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public void CustomEndpointRequiresKeysAndHttpsOutsideDevelopment()
    {
        var configuration = new ConfigurationManager
        {
            ["Storage:Bucket"] = "private-files",
            ["Storage:Endpoint"] = "http://minio:9000"
        };
        var services = new ServiceCollection();
        Assert.Throws<InvalidOperationException>(() => services.AddObjectStorage(configuration, true));
        configuration["Storage:AccessKey"] = "synthetic";
        configuration["Storage:SecretKey"] = Guid.NewGuid().ToString("N");
        Assert.Throws<InvalidOperationException>(() => services.AddObjectStorage(configuration, false));
        services.AddObjectStorage(configuration, true);
        using var provider = services.BuildServiceProvider();
        Assert.IsType<S3ObjectStorage>(provider.GetRequiredService<IObjectStorage>());
    }

    private static WebApplicationFactory<Program> Host(FileStore store, IObjectStorage? storage = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Development")
            .UseSetting("ConnectionStrings:Postgres", "Host=localhost")
            .UseSetting("Auth:LocalDemo", "true")
            .UseSetting("Enterprise:LocalLab", "true")
            .UseSetting("Storage:Bucket", "")
            .ConfigureServices(services =>
            {
                services.AddSingleton<IEnterpriseStore>(store);
                services.AddSingleton<IRequestAudit>(store);
                if (storage is not null)
                    services.AddSingleton(storage);
            }));

    private sealed class FileStore : IEnterpriseStore, IRequestAudit
    {
        public Guid? FileId
        {
            get; private set;
        }

        public Task<JsonElement> ExecuteAsync(EnterpriseScope scope, EnterpriseAction action,
            IReadOnlyDictionary<string, object> parameters, CancellationToken cancellationToken)
        {
            Assert.Equal(EnterpriseAction.ArchiveFileRequested, action);
            Assert.Equal("lab-admin", scope.Subject);
            FileId = (Guid)parameters["id"];
            return Task.FromResult(JsonSerializer.SerializeToElement(new
            {
                tenantId = scope.TenantId,
                data = "AQID"
            }));
        }

        public Task WriteAsync(RequestAudit entry, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class MemoryStorage(bool fail = false) : IObjectStorage
    {
        public string? Key
        {
            get; private set;
        }
        public byte[]? Content
        {
            get; private set;
        }

        public async Task UploadAsync(string key, Stream content, string contentType, CancellationToken cancellationToken)
        {
            if (fail)
                throw new IOException("internal provider details");

            Key = key;
            using var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, cancellationToken);
            Content = buffer.ToArray();
        }
    }
}
