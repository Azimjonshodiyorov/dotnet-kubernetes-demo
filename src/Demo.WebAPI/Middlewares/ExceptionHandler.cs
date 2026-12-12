using Demo.Application.Features.Enterprise;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Demo.WebAPI.Middlewares;

public sealed class ExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ExceptionHandler> _logger;

    public ExceptionHandler(ILogger<ExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is EnterpriseException expected)
        {
            context.Response.StatusCode = expected.Status;
            var details = new ProblemDetails { Status = expected.Status, Title = expected.Message };
            details.Extensions["traceId"] = context.TraceIdentifier;
            await context.Response.WriteAsJsonAsync(details, options: null,
                contentType: "application/problem+json", cancellationToken: cancellationToken);
            return true;
        }

        _logger.LogError(
            exception,
            "Unhandled request {TraceId}",
            context.TraceIdentifier);

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

        var problem = new ProblemDetails
        {
            Status = context.Response.StatusCode,
            Title = "Internal server error"
        };

        problem.Extensions["traceId"] = context.TraceIdentifier;

        // Stack trace faqat server logida qoladi.
        await context.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: cancellationToken);

        return true;
    }
}
