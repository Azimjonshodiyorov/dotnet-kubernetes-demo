using Demo.Application;
using Demo.WebAPI.Authorization;
using Microsoft.AspNetCore.Authorization;
using Demo.Application.Features.Schools;
using Demo.Domain;
using Demo.WebAPI.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace Demo.WebAPI.Controllers;

[ApiController]
[Route("api/schools")]
public sealed class SchoolsController : ControllerBase
{
    private readonly Schools _schools;

    public SchoolsController(Schools schools)
    {
        _schools = schools;
    }

    [HttpGet]
    [Authorize(Policy = IdentityExtensions.ReadSchools)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<School>>>(200)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var schools = await _schools.List(cancellationToken);

        return Ok(new ApiResponse<IReadOnlyList<School>>(
            true,
            schools,
            HttpContext.TraceIdentifier));
    }

    [HttpPost]
    [Authorize(Policy = IdentityExtensions.WriteSchools)]
    [ProducesResponseType<ApiResponse<School>>(201)]
    [ProducesResponseType<ProblemDetails>(400)]
    public async Task<IActionResult> Create(
        CreateSchool command,
        CancellationToken cancellationToken)
    {
        var result = await _schools.Create(command, cancellationToken);

        if (!result.IsSuccess)
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = result.Error!.Message
            };

            problem.Extensions["code"] = result.Error.Code;
            problem.Extensions["traceId"] = HttpContext.TraceIdentifier;

            return BadRequest(problem);
        }

        var response = new ApiResponse<School>(
            true,
            result.Value!,
            HttpContext.TraceIdentifier);

        return StatusCode(StatusCodes.Status201Created, response);
    }
}
