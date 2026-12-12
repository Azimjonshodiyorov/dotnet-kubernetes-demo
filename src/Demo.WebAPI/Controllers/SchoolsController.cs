using Demo.Application;
using Demo.Application.Features.Schools;
using Demo.WebAPI.Contracts;
using Microsoft.AspNetCore.Mvc;
namespace Demo.WebAPI.Controllers;
[ApiController,Route("api/schools")]
public sealed class SchoolsController(Schools schools):ControllerBase {
 [HttpGet] public async Task<IActionResult> List(CancellationToken ct)=>
  Ok(new ApiResponse<IReadOnlyList<Demo.Domain.School>>(true,await schools.List(ct),HttpContext.TraceIdentifier));
 [HttpPost] public async Task<IActionResult> Create(CreateSchool command,CancellationToken ct){
  var result=await schools.Create(command,ct);
  if(!result.IsSuccess)return Problem(statusCode:400,title:"Validation failed",detail:result.Error!.Message,extensions:new Dictionary<string,object?>{{"code",result.Error.Code}});
  return StatusCode(201,new ApiResponse<Demo.Domain.School>(true,result.Value!,HttpContext.TraceIdentifier));
 }
}
