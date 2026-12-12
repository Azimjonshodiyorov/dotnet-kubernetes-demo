using System.Text.Json;
using Demo.Application.Features.Enterprise;
using Microsoft.AspNetCore.Mvc;

namespace Demo.WebAPI.Controllers.Enterprise;

[ApiController]
[Route("api/enterprise")]
public sealed class AdministrationController(IEnterpriseStore store, IConfiguration configuration, IHostEnvironment environment)
    : EnterpriseControllerBase(store, configuration, environment)
{
    [HttpGet("identity")]
    public Task<IActionResult> Identity(CancellationToken token) => Run(EnterpriseAction.Identity, token);
    [HttpGet("permissions")]
    public Task<IActionResult> Permissions(CancellationToken token) => Run(EnterpriseAction.Permissions, token);
    [HttpGet("members")]
    public Task<IActionResult> Members(CancellationToken token, string after = "") =>
        Run(EnterpriseAction.Members, token, ("after", after));
    [HttpPut("members")]
    public Task<IActionResult> SaveMember(MemberInput input, CancellationToken token)
    {
        if (input.Role is not ("admin" or "editor" or "viewer"))
            throw new EnterpriseException(400, "Invalid role.");
        return Run(EnterpriseAction.SaveMember, token, ("subject", Text(input.Subject, 200)),
            ("name", Text(input.DisplayName, 200)), ("role", input.Role), ("active", input.Active));
    }
    [HttpGet("organizations")]
    public Task<IActionResult> Organizations(CancellationToken token, Guid after = default) =>
        Run(EnterpriseAction.Organizations, token, ("after", after));
    [HttpPost("organizations")]
    public Task<IActionResult> CreateOrganization(NameInput input, CancellationToken token) =>
        Run(EnterpriseAction.CreateOrganization, token, ("id", Guid.NewGuid()), ("name", Text(input.Name, 200)));
    [HttpPut("organizations/{id:guid}")]
    public Task<IActionResult> RenameOrganization(Guid id, NameInput input, CancellationToken token) =>
        Run(EnterpriseAction.RenameOrganization, token, ("id", id), ("name", Text(input.Name, 200)));
    [HttpPut("quota/files")]
    public Task<IActionResult> SaveFileQuota(FileQuotaInput input, CancellationToken token)
    {
        if (input.Limit is < 1 or > 1099511627776L)
            throw new EnterpriseException(400, "Invalid file quota.");
        return Run(EnterpriseAction.SaveFileQuota, token, ("limit", input.Limit));
    }
    public sealed record FileQuotaInput(long Limit);
    [HttpGet("audit")]
    public Task<IActionResult> Audit(CancellationToken token, long before = long.MaxValue) =>
        Run(EnterpriseAction.Audit, token, ("before", before));
    [HttpGet("settings")]
    public Task<IActionResult> Settings(CancellationToken token) => Run(EnterpriseAction.Settings, token);
    [HttpPut("settings")]
    public Task<IActionResult> SaveSetting(SettingInput input, CancellationToken token)
    {
        if (!((input.Key == "locale" && (input.Value is "uz" or "ru" or "en")) ||
            (input.Key == "reports.enabled" && (input.Value is "true" or "false"))))
            throw new EnterpriseException(400, "Unsupported setting.");
        return Run(EnterpriseAction.SaveSetting, token, ("key", input.Key), ("value", input.Value));
    }
    [HttpGet("quota")]
    public Task<IActionResult> Quota(CancellationToken token) => Run(EnterpriseAction.Quota, token);
    [HttpPut("quota")]
    public Task<IActionResult> SaveQuota(QuotaInput input, CancellationToken token)
    {
        if (input.Limit is < 1 or > 1000000)
            throw new EnterpriseException(400, "Invalid limit.");
        return Run(EnterpriseAction.SaveQuota, token, ("limit", input.Limit));
    }
    public sealed record MemberInput(string Subject, string DisplayName, string Role, bool Active);
    public sealed record NameInput(string Name);
    public sealed record SettingInput(string Key, string Value);
    public sealed record QuotaInput(int Limit);
}
