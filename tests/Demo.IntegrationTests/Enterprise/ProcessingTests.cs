using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Demo.Application.Common;
using Demo.Application.Features.Enterprise;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Demo.IntegrationTests.Enterprise;

public sealed class ProcessingTests
{
    [Theory]
    [InlineData("viewer", false, HttpStatusCode.Forbidden)]
    [InlineData("editor", false, HttpStatusCode.ServiceUnavailable)]
    [InlineData("admin", true, HttpStatusCode.OK)]
    public async Task GatewayChecksMembershipAndReplacesHeaders(string role, bool enabled, HttpStatusCode expected)
    {
        var store = new Membership(role);
        var token = Guid.NewGuid().ToString("N");
        using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Development")
            .UseSetting("ConnectionStrings:Postgres", "Host=localhost")
            .UseSetting("Auth:LocalDemo", "true")
            .UseSetting("Enterprise:LocalLab", "true")
            .UseSetting("Processing:Url", enabled ? "http://document-api:8000/" : "")
            .UseSetting("Processing:Token", token)
            .ConfigureServices(services =>
            {
                services.AddSingleton<IEnterpriseStore>(store);
                services.AddSingleton<IRequestAudit>(store);
                services.AddHttpClient("processing").ConfigurePrimaryHttpMessageHandler(() => new Handler(token));
            }));
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Add("X-Owner", "spoofed");
        using var response = await client.PostAsJsonAsync("/api/enterprise/processing", new { size = 25, mode = "csv" });
        Assert.Equal(expected, response.StatusCode);
        if (enabled)
            Assert.Equal("{}", await response.Content.ReadAsStringAsync());
    }

    private sealed class Handler(string token) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("http://document-api:8000/", request.RequestUri!.AbsoluteUri);
            Assert.Equal(token, request.Headers.GetValues("X-Token").Single());
            Assert.Matches("^[a-f0-9]{64}$", request.Headers.GetValues("X-Owner").Single());
            Assert.Contains("csv", await request.Content!.ReadAsStringAsync(ct));
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}") };
        }
    }

    private sealed class Membership(string role) : IEnterpriseStore, IRequestAudit
    {
        public Task<JsonElement> ExecuteAsync(EnterpriseScope scope, EnterpriseAction action,
            IReadOnlyDictionary<string, object> parameters, CancellationToken cancellationToken)
        {
            Assert.Equal(EnterpriseAction.Identity, action);
            return Task.FromResult(JsonSerializer.SerializeToElement(new
            {
                tenantId = scope.TenantId, subject = scope.Subject, role
            }));
        }

        public Task WriteAsync(RequestAudit entry, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
