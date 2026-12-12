namespace Demo.Application.Features.Enterprise;

public sealed record EnterpriseScope(Guid TenantId, string Subject);
public sealed class EnterpriseException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}
