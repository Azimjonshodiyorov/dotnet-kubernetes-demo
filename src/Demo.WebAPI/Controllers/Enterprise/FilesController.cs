using System.Text.Json;
using Demo.Application.Features.Enterprise;
using Microsoft.AspNetCore.Mvc;

namespace Demo.WebAPI.Controllers.Enterprise;

[ApiController]
[Route("api/enterprise")]
public sealed class FilesController(IEnterpriseStore store,IConfiguration configuration,IHostEnvironment environment)
    : EnterpriseControllerBase(store,configuration,environment)
{
    [HttpGet("files")]
    public Task<IActionResult> Files(CancellationToken token,Guid after=default) =>
        Run(EnterpriseAction.Files,token,("after",after));
    [HttpPost("files")]
    [RequestSizeLimit(1500000)]
    public Task<IActionResult> Upload(FileInput input,CancellationToken token)
    {
        var name=Text(input.Name,200);
        if(name.Contains('/') || name.Contains('\\') || name.Any(char.IsControl))
            throw new EnterpriseException(400,"Invalid file name.");
        byte[] bytes;
        try { bytes=Convert.FromBase64String(input.Data ?? ""); }
        catch(FormatException) { throw new EnterpriseException(400,"Invalid base64."); }
        if(bytes.Length is <1 or >1048576)
            throw new EnterpriseException(400,"File size must be 1 byte to 1 MiB.");
        return Run(EnterpriseAction.UploadFile,token,("id",Guid.NewGuid()),("name",name),("data",bytes));
    }
    [HttpDelete("files/{id:guid}")]
    public Task<IActionResult> Delete(Guid id,CancellationToken token) =>
        Run(EnterpriseAction.DeleteFile,token,("id",id));
    [HttpGet("files/{id:guid}")]
    public async Task<IActionResult> Download(Guid id,CancellationToken token)
    {
        var result=await Execute(EnterpriseAction.DownloadFile,token,("id",id));
        Response.Headers["X-Content-Type-Options"]="nosniff";
        Response.Headers["Cache-Control"]="no-store";
        return File(Convert.FromBase64String(result.GetProperty("data").GetString()!),
            "application/octet-stream",result.GetProperty("name").GetString());
    }
    public sealed record FileInput(string Name,string Data);
}
