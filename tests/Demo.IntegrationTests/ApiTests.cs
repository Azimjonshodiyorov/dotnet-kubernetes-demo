using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Demo.Application;
using Demo.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Demo.IntegrationTests;

public class ApiTests
{
    [Theory]
    [InlineData("Development", false)]
    [InlineData("Production", true)]
    public async Task LoginDiscoveryIsPublicAndOmitsSecrets(string environment, bool enabled)
    {
        using var host = Host(environment);
        using var client = host.CreateClient();
        var settings = await client.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/auth/config");
        Assert.Equal(enabled, settings.GetProperty("enabled").GetBoolean());
        Assert.Equal(enabled ? "https://issuer.invalid" : "", settings.GetProperty("authority").GetString());
        Assert.False(settings.GetProperty("storageEnabled").GetBoolean());
        Assert.False(settings.TryGetProperty("clientSecret", out _));
    }

    [Fact]
    public async Task AnalyticsCanBeDisabledIndependently()
    {
        using var host = Host("Development");
        using var client = host.CreateClient();
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/api/catalog/regions")).StatusCode);
    }

    private static WebApplicationFactory<Program> Host(string environment) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment)
                .UseSetting("ConnectionStrings:Postgres", "Host=localhost")
                .UseSetting("Auth:LocalDemo", "true")
                .UseSetting("Auth:Authority", "https://issuer.invalid")
                .UseSetting("Auth:Audience", "catalog")
                .ConfigureServices(services => services.AddSingleton<ISchoolRepository>(new MemorySchools()));
        });

    [Fact]
    public async Task ProductionIgnoresDemoFlag()
    {
        using var host = Host("Production");
        using var client = host.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/mcp", new {})).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/catalog/regions")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/schools")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/schools", new {})).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/openapi/v1.json")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
    }

    [Fact]
    public async Task WriteRequiresRoleAndCorrectAudience()
    {
        var key = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));
        const string issuer = "https://issuer.invalid";
        using var production = Host("Production");
        using var host = production.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.Configure<JwtBearerOptions>("Bearer", options =>
            {
                options.Configuration = new OpenIdConnectConfiguration { Issuer = issuer };
                options.Configuration.SigningKeys.Add(key);
            })));
        using var client = host.CreateClient();

        async Task<HttpStatusCode> Write(string audience, string role)
        {
            var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = issuer,
                Audience = audience,
                Claims = new Dictionary<string, object> { ["roles"] = role },
                SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
            });
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await client.PostAsJsonAsync("/api/schools", new { name = "Atlas", region = "Navoiy" });
            return response.StatusCode;
        }

        Assert.Equal(HttpStatusCode.Unauthorized, await Write("another-api", "schools.write"));
        Assert.Equal(HttpStatusCode.Forbidden, await Write("catalog", "reader"));
        Assert.Equal(HttpStatusCode.Created, await Write("catalog", "schools.write"));
    }

    [Fact]
    public async Task DemoValidatesBeforeSaving()
    {
        using var host = Host("Development");
        using var client = host.CreateClient();
        Assert.Contains("/api/schools", await client.GetStringAsync("/openapi/v1.json"));
        using var invalid = await client.PostAsJsonAsync("/api/catalog/search", new { embedding = new[] { 1f } });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var bad = await client.PostAsJsonAsync("/api/schools", new { name = " ", region = "Navoiy" });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var created = await client.PostAsJsonAsync("/api/schools", new { name = "Atlas", region = "Navoiy" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.True(created.Headers.Contains("X-Request-Id"));
        Assert.Contains("Atlas", await client.GetStringAsync("/api/schools"));
    }

    private sealed class MemorySchools : ISchoolRepository
    {
        private readonly List<School> schools = [];
        public Task<IReadOnlyList<School>> List(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<School>>(schools);

        public Task Add(School school, CancellationToken cancellationToken)
        {
            schools.Add(school);
            return Task.CompletedTask;
        }
    }
}
