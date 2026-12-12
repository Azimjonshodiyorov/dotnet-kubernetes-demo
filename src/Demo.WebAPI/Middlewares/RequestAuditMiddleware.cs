using Demo.Application.Common;
using Microsoft.AspNetCore.Routing;

namespace Demo.WebAPI.Middlewares;

public sealed class RequestAuditMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestAuditMiddleware> _logger;

    public RequestAuditMiddleware(RequestDelegate next, ILogger<RequestAuditMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IRequestAudit audit)
    {
        await _next(context);

        if (!HttpMethods.IsPost(context.Request.Method) &&
            !HttpMethods.IsPut(context.Request.Method) &&
            !HttpMethods.IsPatch(context.Request.Method) &&
            !HttpMethods.IsDelete(context.Request.Method))
        {
            return;
        }

        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "unmatched";

        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));

            await audit.WriteAsync(new RequestAudit(
                context.User.FindFirst("sub")?.Value,
                context.Request.Method,
                route,
                context.Response.StatusCode,
                context.TraceIdentifier), timeout.Token);
        }
        catch (Exception exception)
        {
            // Operational audit is best effort; regulated business audit belongs in the transaction.
            _logger.LogWarning("Request audit failed: {ErrorType}", exception.GetType().Name);
        }
    }
}
