using System.Security.Cryptography;
using System.Text;
using Demo.Application.Features.Enterprise;
using Microsoft.AspNetCore.Mvc;

namespace Demo.WebAPI.Controllers.Enterprise;

[ApiController]
[Route("api/enterprise/processing")]
public sealed class ProcessingController(IEnterpriseStore store, IConfiguration configuration,
    IHostEnvironment environment, IHttpClientFactory clients)
    : EnterpriseControllerBase(store, configuration, environment)
{
    [HttpPost]
    [RequestSizeLimit(32768)]
    public Task Start(CancellationToken token) => Forward("", token, "application/json");

    [HttpPut("{id:guid}/{part:int:min(1):max(1280)}")]
    [RequestSizeLimit(8388608)]
    public Task Upload(Guid id, int part, CancellationToken token) =>
        Forward($"{id:D}/{part}", token, "application/octet-stream");

    [HttpPost("{id:guid}")]
    public Task Finish(Guid id, CancellationToken token) => Forward($"{id:D}", token);

    [HttpGet("{id:guid}")]
    public Task State(Guid id, CancellationToken token) => Forward($"{id:D}", token);

    [HttpGet("{id:guid}/result")]
    public Task ResultFile(Guid id, CancellationToken token) => Forward($"{id:D}/result", token);

    private async Task Forward(string path, CancellationToken token, string? type = null)
    {
        var identity = await Execute(EnterpriseAction.Identity, token);
        if (identity.GetProperty("role").GetString() is not ("admin" or "editor"))
            throw new EnterpriseException(403, "Editor membership required.");

        var secret = Settings["Processing:Token"];
        if (secret is not { Length: >= 32 } ||
            !Uri.TryCreate(Settings["Processing:Url"], UriKind.Absolute, out var endpoint) ||
            !(endpoint.Scheme == "https" || (IsDevelopment && endpoint.Scheme == "http")) ||
            endpoint.UserInfo.Length != 0 || endpoint.AbsolutePath != "/" || endpoint.Query.Length > 0 ||
            endpoint.Fragment.Length > 0)
            throw new EnterpriseException(503, "Document processing is disabled.");

        var owner = identity.GetProperty("tenantId").GetGuid().ToString("D") + "/" +
                    identity.GetProperty("subject").GetString();
        using var request = new HttpRequestMessage(new HttpMethod(Request.Method), new Uri(endpoint, path));
        request.Headers.Add("X-Owner", Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(owner))));
        request.Headers.Add("X-Token", secret);
        if (type != null)
        {
            if (Request.ContentType?.Split(';')[0].Trim() != type)
                throw new EnterpriseException(415, "Unexpected document content type.");
            request.Content = new StreamContent(Request.Body);
            request.Content.Headers.ContentType = new(type);
            request.Content.Headers.ContentLength = Request.ContentLength;
        }

        using var client = clients.CreateClient("processing");
        using var result = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        Response.StatusCode = (int)result.StatusCode;
        Response.Headers.CacheControl = "no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        if (!result.IsSuccessStatusCode) return;
        Response.ContentType = path.EndsWith("/result", StringComparison.Ordinal)
            ? "application/octet-stream" : "application/json";
        await result.Content.CopyToAsync(Response.Body, token);
    }
}
