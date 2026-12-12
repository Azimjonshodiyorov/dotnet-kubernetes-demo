using System.Text.Json;
using Demo.Application.Features.Enterprise;
using Npgsql;

namespace Demo.Persistence.Features.Enterprise;

public sealed partial class EnterpriseStore(NpgsqlDataSource dataSource, bool requireRls = false) : IEnterpriseStore
{
    private sealed record Operation(string Role, bool Writes, string Sql);
    private static Operation GetOperation(EnterpriseAction action) =>
        Administration(action) ?? Workflow(action) ?? Notifications(action) ?? Data(action) ?? Integration(action) ?? throw new ArgumentOutOfRangeException(nameof(action));

    public async Task<JsonElement> ExecuteAsync(EnterpriseScope scope, EnterpriseAction action,
        IReadOnlyDictionary<string, object> parameters, CancellationToken cancellationToken)
    {
        var operation = GetOperation(action);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await EnterpriseSecurity.SetTenant(connection,transaction,scope.TenantId,cancellationToken);
        if (requireRls)
        {
            await using var guard = new NpgsqlCommand(EnterpriseSecurity.ApiRoleCheck,connection,transaction);
            if (await guard.ExecuteScalarAsync(cancellationToken) is not true)
                throw new EnterpriseException(503,"Enterprise database runtime role is not safe.");
        }
        await using var membership = new NpgsqlCommand("""
            SELECT m.role FROM enterprise.member m JOIN enterprise.tenant t ON t.id=m.tenant_id
            WHERE m.tenant_id=@tenant AND m.subject=@actor AND m.active AND t.active
            FOR SHARE OF m
            """, connection, transaction);
        BindScope(membership, scope);
        if (await membership.ExecuteScalarAsync(cancellationToken) is not string role || !Allows(role, operation.Role))
            throw new EnterpriseException(403,"Tenant membership or permission required.");
        if (action is EnterpriseAction.Reports or EnterpriseAction.EnqueueJob)
        {
            await using var feature = new NpgsqlCommand("""
                SELECT value FROM enterprise.setting WHERE tenant_id=@tenant AND key='reports.enabled'
                """, connection, transaction);
            feature.Parameters.AddWithValue("tenant",scope.TenantId);
            if (await feature.ExecuteScalarAsync(cancellationToken) is string value && value=="false")
                throw new EnterpriseException(403,"Reporting is disabled.");
        }
        try
        {
            await using var command = new NpgsqlCommand(operation.Sql,connection,transaction);
            BindScope(command,scope);
            foreach(var parameter in parameters)
            {
                if(parameter.Key is "tenant" or "actor") throw new ArgumentException("Reserved scope parameter.");
                command.Parameters.AddWithValue(parameter.Key,parameter.Value);
            }
            if(await command.ExecuteScalarAsync(cancellationToken) is not string json)
                throw new EnterpriseException(operation.Writes?409:404,operation.Writes?"Operation conflicts with state or quota.":"Resource not found.");
            if(operation.Writes)
            {
                await using var audit = new NpgsqlCommand("""
                    INSERT INTO enterprise.audit(tenant_id,actor,action) VALUES(@tenant,@actor,@action)
                    """,connection,transaction);
                BindScope(audit,scope);
                audit.Parameters.AddWithValue("action",action.ToString());
                await audit.ExecuteNonQueryAsync(cancellationToken);
            }
            var result=JsonSerializer.Deserialize<JsonElement>(json);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch(PostgresException error) when(error.SqlState is "23505" or "23503" or "23514")
        {
            throw new EnterpriseException(409,"Resource conflicts with an existing record or constraint.");
        }
    }

    private static bool Allows(string role,string required) =>
        role=="admin" || (role=="editor" && (required is "editor" or "viewer")) || (role=="viewer" && required=="viewer");

    private static void BindScope(NpgsqlCommand command,EnterpriseScope scope)
    {
        command.Parameters.AddWithValue("tenant",scope.TenantId);
        command.Parameters.AddWithValue("actor",scope.Subject);
    }
}
