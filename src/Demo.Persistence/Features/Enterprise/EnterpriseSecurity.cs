using Npgsql;

namespace Demo.Persistence.Features.Enterprise;

public static class EnterpriseSecurity
{
    public const string ApiRoleCheck = """
        SELECT NOT (rolsuper OR rolbypassrls OR rolcreaterole)
          AND pg_has_role(current_user,'enterprise_api','USAGE')
          AND NOT pg_has_role(current_user,'enterprise_jobs','MEMBER')
          AND NOT EXISTS (
            SELECT 1 FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
            WHERE n.nspname='enterprise' AND c.relkind IN ('r','p')
            AND (NOT c.relrowsecurity OR NOT c.relforcerowsecurity
                 OR pg_has_role(current_user,c.relowner,'MEMBER')))
          AND to_regclass('enterprise.document_history') IS NOT NULL
          AND (SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
               WHERE n.nspname='enterprise' AND c.relkind IN ('r','p')) >= 12
        FROM pg_roles WHERE rolname=current_user
        """;

    public static async Task SetTenant(NpgsqlConnection connection, NpgsqlTransaction transaction,
        Guid tenant, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT set_config('enterprise.tenant_id',@tenant,true)", connection, transaction);
        command.Parameters.AddWithValue("tenant", tenant.ToString());
        await command.ExecuteScalarAsync(cancellationToken);
    }
}
