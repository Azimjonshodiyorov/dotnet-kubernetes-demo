using System.Text.Json;
using Demo.Application.Features.Enterprise;
using Microsoft.AspNetCore.Mvc;

namespace Demo.WebAPI.Controllers.Enterprise;

[ApiController]
[Route("api/enterprise")]
public sealed class DataController(IEnterpriseStore store, IConfiguration configuration, IHostEnvironment environment)
    : EnterpriseControllerBase(store, configuration, environment)
{
    [HttpGet("reports")]
    public Task<IActionResult> Reports(CancellationToken token) => Run(EnterpriseAction.Reports, token);
    [HttpGet("dashboard")]
    public Task<IActionResult> Dashboard(CancellationToken token) => Run(EnterpriseAction.Dashboard, token);
    [HttpGet("search")]
    public Task<IActionResult> Search(string query, CancellationToken token) =>
        Run(EnterpriseAction.Search, token, ("query", Text(query, 100)));
    [HttpGet("localization")]
    public Task<IActionResult> Localization(CancellationToken token) => Run(EnterpriseAction.Localization, token);
    [HttpPost("import/organizations")]
    public Task<IActionResult> Import(ImportInput input, CancellationToken token)
    {
        if (input.Names is null || input.Names.Length is < 1 or > 100)
            throw new EnterpriseException(400, "Import 1 to 100 names per request.");
        return Run(EnterpriseAction.ImportOrganizations, token, ("names", input.Names.Select(n => Text(n, 200)).Distinct().ToArray()));
    }
    [HttpGet("export/organizations")]
    public Task<IActionResult> Export(CancellationToken token, Guid after = default) =>
        Run(EnterpriseAction.ExportOrganizations, token, ("after", after));
    public sealed record ImportInput(string[] Names);
}
