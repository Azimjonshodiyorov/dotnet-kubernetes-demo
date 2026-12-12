using Demo.Application.Common;
using Demo.Application.Features.Enterprise;
using Demo.WebAPI.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace Demo.WebAPI.Controllers.Enterprise;

[ApiController]
[Route("api/enterprise")]
public sealed class FilesController(IEnterpriseStore store, IConfiguration configuration, IHostEnvironment environment)
    : EnterpriseControllerBase(store, configuration, environment)
{
    [HttpGet("files")]
    public Task<IActionResult> Files(CancellationToken token, Guid after = default) =>
        Run(EnterpriseAction.Files, token, ("after", after));
    [HttpPost("files")]
    [RequestSizeLimit(1500000)]
    public Task<IActionResult> Upload(FileInput input, CancellationToken token)
    {
        var name = Text(input.Name, 200);
        if (name.Contains('/') || name.Contains('\\') || name.Any(char.IsControl))
            throw new EnterpriseException(400, "Invalid file name.");
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(input.Data ?? "");
        }
        catch (FormatException) { throw new EnterpriseException(400, "Invalid base64."); }
        if (bytes.Length is < 1 or > 1048576)
            throw new EnterpriseException(400, "File size must be 1 byte to 1 MiB.");
        return Run(EnterpriseAction.UploadFile, token, ("id", Guid.NewGuid()), ("name", name), ("data", bytes));
    }
    [HttpPut("files/{id:guid}/archive")]
    public async Task<IActionResult> Archive(
        Guid id,
        CancellationToken token,
        [FromServices] ILogger<FilesController> logger,
        [FromServices] IObjectStorage? storage = null)
    {
        if (storage is null)
            throw new EnterpriseException(503, "File archiving is disabled.");

        // Authorize the tenant and record the request before accessing external storage.
        var result = await Execute(EnterpriseAction.ArchiveFileRequested, token, ("id", id));
        var tenantId = result.GetProperty("tenantId").GetGuid();
        var key = $"enterprise/{tenantId:D}/files/{id:D}";
        using var content = new MemoryStream(Convert.FromBase64String(result.GetProperty("data").GetString()!));
        try
        {
            await storage.UploadAsync(key, content, "application/octet-stream", token);
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("File archive failed ({ErrorType}), trace {TraceId}",
                exception.GetType().Name, HttpContext.TraceIdentifier);
            throw new EnterpriseException(503, "File archive is temporarily unavailable.");
        }

        return Ok(new ApiResponse<ArchiveResult>(true, new(id, true), HttpContext.TraceIdentifier));
    }

    [HttpDelete("files/{id:guid}")]
    public Task<IActionResult> Delete(Guid id, CancellationToken token) =>
        Run(EnterpriseAction.DeleteFile, token, ("id", id));
    [HttpGet("files/{id:guid}")]
    public async Task<IActionResult> Download(Guid id, CancellationToken token)
    {
        var result = await Execute(EnterpriseAction.DownloadFile, token, ("id", id));
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "no-store";
        return File(Convert.FromBase64String(result.GetProperty("data").GetString()!),
            "application/octet-stream", result.GetProperty("name").GetString());
    }
    public sealed record FileInput(string Name, string Data);
    public sealed record ArchiveResult(Guid Id, bool Archived);
}
