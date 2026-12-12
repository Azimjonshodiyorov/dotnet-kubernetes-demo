using Demo.Application.Features.Schools;
using Demo.WebAPI.Authorization;
using Demo.WebAPI.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Demo.WebAPI.Controllers;

[ApiController]
[Route("api/v1/schools")]
[Authorize(Policy = IdentityExtensions.ReadSchools)]
public sealed class SchoolQueriesController : ControllerBase
{
    private readonly ISchoolReadService _reader;

    public SchoolQueriesController(ISchoolReadService reader)
    {
        _reader = reader;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] SchoolQuery query,
        CancellationToken cancellationToken)
    {
        if (query.Search?.Length > 200)
            return Problem(statusCode: 400, title: "Search must be at most 200 characters.");
        var page = await _reader.QueryAsync(query, cancellationToken);

        return Ok(new ApiResponse<SchoolPage>(true, page, HttpContext.TraceIdentifier));
    }
}
