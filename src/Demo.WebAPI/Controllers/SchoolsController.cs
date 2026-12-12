using Demo.Application;
using Microsoft.AspNetCore.Mvc;
namespace Demo.WebAPI.Controllers;
[ApiController, Route("api/schools")]
public sealed class SchoolsController(Schools schools):ControllerBase {
 [HttpGet] public async Task<IActionResult> List(CancellationToken ct)=>Ok(await schools.List(ct));
 [HttpPost] public async Task<IActionResult> Create(CreateSchool input,CancellationToken ct){
 try {return StatusCode(201,await schools.Create(input.Name,input.Region,ct));}
 catch(ArgumentException e){return BadRequest(new {error=e.Message});}
 }
}
public sealed record CreateSchool(string Name,string Region);
