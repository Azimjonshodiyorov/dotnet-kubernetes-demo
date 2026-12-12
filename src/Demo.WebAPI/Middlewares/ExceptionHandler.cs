using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
namespace Demo.WebAPI.Middlewares;
// Noma'lum xatoda stack trace mijozga chiqmaydi. Log orqali traceId bilan topiladi.
public sealed class ExceptionHandler(ILogger<ExceptionHandler> logger):IExceptionHandler {
 public async ValueTask<bool> TryHandleAsync(HttpContext context,Exception exception,CancellationToken ct){
  logger.LogError(exception,"Unhandled request {TraceId}",context.TraceIdentifier);
  context.Response.StatusCode=500;
  await context.Response.WriteAsJsonAsync(new ProblemDetails{
   Status=500,Title="Internal server error",Extensions={{"traceId",context.TraceIdentifier}}
  },contentType:"application/problem+json",cancellationToken:ct);
  return true;
 }
}
