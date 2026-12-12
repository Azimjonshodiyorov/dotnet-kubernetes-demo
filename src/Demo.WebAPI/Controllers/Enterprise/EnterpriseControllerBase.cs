using System.Text.Json;
using Demo.Application.Features.Enterprise;
using Demo.WebAPI.Authorization;
using Demo.WebAPI.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace Demo.WebAPI.Controllers.Enterprise;

public abstract class EnterpriseControllerBase(IEnterpriseStore store, IConfiguration configuration,
    IHostEnvironment environment) : ControllerBase
{
    protected EnterpriseScope Scope()
    {
        if (environment.IsDevelopment() && configuration.GetValue<bool>("Enterprise:LocalLab") &&
            !IdentityExtensions.IsEnabled(configuration, environment))
            return new(Guid.Parse("10000000-0000-0000-0000-000000000001"),"lab-admin");

        var subject=User.FindFirst("sub")?.Value;
        if(User.Identity?.IsAuthenticated!=true || string.IsNullOrWhiteSpace(subject) ||
            subject.Length>200 || !Guid.TryParse(User.FindFirst("tenant_id")?.Value,out var tenant) || tenant==Guid.Empty)
            throw new EnterpriseException(403,"Valid subject and tenant membership are required.");
        return new(tenant,subject);
    }

    protected Task<JsonElement> Execute(EnterpriseAction action,CancellationToken token,
        params (string Key,object Value)[] values) =>
        store.ExecuteAsync(Scope(),action,values.ToDictionary(x=>x.Key,x=>x.Value),token);

    protected async Task<IActionResult> Run(EnterpriseAction action,CancellationToken token,
        params (string Key,object Value)[] values) =>
        Ok(new ApiResponse<JsonElement>(true,await Execute(action,token,values),HttpContext.TraceIdentifier));

    protected static string Text(string? value,int max)
    {
        if(string.IsNullOrWhiteSpace(value)||value.Length>max)
            throw new EnterpriseException(400,$"A nonempty value of at most {max} characters is required.");
        return value.Trim();
    }

    protected static int Version(int value) => value>0?value:
        throw new EnterpriseException(400,"A positive version is required.");
}
