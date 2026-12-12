using System.Text.Json;
using Demo.Application.Features.Enterprise;
using Microsoft.AspNetCore.Mvc;

namespace Demo.WebAPI.Controllers.Enterprise;

[ApiController]
[Route("api/enterprise")]
public sealed class WorkflowController(IEnterpriseStore store, IConfiguration configuration, IHostEnvironment environment)
    : EnterpriseControllerBase(store, configuration, environment)
{
    [HttpGet("documents")]
    public Task<IActionResult> Documents(CancellationToken token, Guid after = default) =>
        Run(EnterpriseAction.Documents, token, ("after", after));
    [HttpGet("documents/{id:guid}/history")]
    public Task<IActionResult> History(Guid id, CancellationToken token, int after = 0) =>
        Run(EnterpriseAction.DocumentHistory, token, ("id", id), ("after", after));
    [HttpPost("documents")]
    public Task<IActionResult> Create(TitleInput input, CancellationToken token) =>
        Run(EnterpriseAction.CreateDocument, token, ("id", Guid.NewGuid()), ("title", Text(input.Title, 200)));
    [HttpPost("documents/{id:guid}/submit")]
    public Task<IActionResult> Submit(Guid id, VersionInput input, CancellationToken token) =>
        Run(EnterpriseAction.SubmitDocument, token, ("id", id), ("version", Version(input.Version)));
    [HttpPost("documents/{id:guid}/decision")]
    public Task<IActionResult> Decide(Guid id, DecisionInput input, CancellationToken token)
    {
        if (input.Decision is not ("approved" or "rejected"))
            throw new EnterpriseException(400, "Invalid workflow decision.");
        return Run(EnterpriseAction.DecideDocument, token, ("id", id),
            ("version", Version(input.Version)), ("decision", input.Decision));
    }
    public sealed record TitleInput(string Title);
    public sealed record VersionInput(int Version);
    public sealed record DecisionInput(int Version, string Decision);
}
