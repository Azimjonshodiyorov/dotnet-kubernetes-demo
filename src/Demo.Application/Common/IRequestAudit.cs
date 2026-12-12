namespace Demo.Application.Common;

public sealed record RequestAudit(
    string? Actor,
    string Method,
    string Route,
    int StatusCode,
    string TraceId);

public interface IRequestAudit
{
    Task WriteAsync(RequestAudit entry, CancellationToken cancellationToken);
}
