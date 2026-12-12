using Demo.WebAPI.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Demo.WebAPI.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthenticationController(
    IOptions<IdentityOptions> identity, IConfiguration configuration) : ControllerBase
{
    [HttpGet("config")]
    [AllowAnonymous]
    [ResponseCache(NoStore = true)]
    public IActionResult Configuration()
    {
        var options = identity.Value;
        return Ok(new
        {
            options.Enabled,
            authority = options.Enabled ? options.Authority : string.Empty,
            clientId = configuration["Identity:ClientId"] ?? "demo-ui",
            scope = configuration["Identity:Scope"] ?? "openid profile email",
            storageEnabled = !string.IsNullOrWhiteSpace(configuration["Storage:Bucket"])
        });
    }
}
