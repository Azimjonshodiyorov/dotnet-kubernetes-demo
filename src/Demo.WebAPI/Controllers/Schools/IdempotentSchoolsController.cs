using Demo.Application.Features.Schools;
using Demo.Domain;
using Demo.WebAPI.Authorization;
using Demo.WebAPI.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Demo.WebAPI.Controllers;

[ApiController]
[Route("api/v1/schools")]
[Authorize(Policy = IdentityExtensions.WriteSchools)]
public sealed class IdempotentSchoolsController : ControllerBase
{
    private readonly IIdempotentSchoolCreator _creator;

    public IdempotentSchoolsController(IIdempotentSchoolCreator creator)
    {
        _creator = creator;
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromHeader(Name = "Idempotency-Key")] string key,
        CreateSchool command,
        CancellationToken cancellationToken)
    {
        var actor = User.FindFirst("sub")?.Value;
        if (User.Identity?.IsAuthenticated == true && string.IsNullOrWhiteSpace(actor))
            return Forbid();

        // Authenticated production users are isolated; local lab uses one demo actor.
        var result = await _creator.CreateAsync(
            actor ?? "local-demo", key, command, cancellationToken);

        if (!result.IsSuccess)
        {
            return Problem(
                statusCode: result.Error!.Code == "conflict" ? 409 : 400,
                title: result.Error.Message);
        }

        return StatusCode(201, new ApiResponse<School>(
            true, result.Value!, HttpContext.TraceIdentifier));
    }
}
