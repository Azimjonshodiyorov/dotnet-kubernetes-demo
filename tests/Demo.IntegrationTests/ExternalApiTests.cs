using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace Demo.IntegrationTests;

public sealed class ExternalApiTests
{
    [Fact]
    public async Task ExternalServer_CanSimulateServiceUnavailable()
    {
        using var server = WireMockServer.Start();

        server.Given(Request.Create().WithPath("/health").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(503));

        using var client = new HttpClient();
        using var response = await client.GetAsync(server.Url + "/health");

        Assert.Equal(503, (int)response.StatusCode);
    }
}
