using System.Text.Json;
using Demo.Application.Features.Enterprise;
using Microsoft.AspNetCore.Mvc;

namespace Demo.WebAPI.Controllers.Enterprise;

[ApiController]
[Route("api/enterprise")]
public sealed class IntegrationController(IEnterpriseStore store, IConfiguration configuration, IHostEnvironment environment)
    : EnterpriseControllerBase(store, configuration, environment)
{
    [HttpGet("integration/events")]
    public Task<IActionResult> Events(CancellationToken token, Guid after = default) =>
        Run(EnterpriseAction.IntegrationEvents, token, ("after", after));
    [HttpPost("integration/events")]
    [RequestSizeLimit(65536)]
    public Task<IActionResult> Receive(EventInput input, CancellationToken token)
    {
        if (input.Payload.ValueKind != JsonValueKind.Object || input.Payload.GetRawText().Length > 32768)
            throw new EnterpriseException(400, "A bounded JSON object is required.");
        return Run(EnterpriseAction.ReceiveEvent, token, ("id", Guid.NewGuid()),
            ("key", Text(input.Key, 128)), ("payload", input.Payload.GetRawText()));
    }
    [HttpGet("jobs")]
    public Task<IActionResult> Jobs(CancellationToken token, Guid after = default) =>
        Run(EnterpriseAction.Jobs, token, ("after", after));
    [HttpPost("jobs/summary")]
    public Task<IActionResult> Enqueue(CancellationToken token) =>
        Run(EnterpriseAction.EnqueueJob, token, ("id", Guid.NewGuid()));
    public sealed record EventInput(string Key, JsonElement Payload);
}
