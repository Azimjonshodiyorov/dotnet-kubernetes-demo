using Demo.Application.Features.Enterprise;

namespace Demo.Persistence.Features.Enterprise;

public sealed partial class EnterpriseStore
{
    private static Operation? Administration(EnterpriseAction action) => action switch
    {
        EnterpriseAction.Identity => new("viewer", false, """
            SELECT jsonb_build_object('tenantId',t.id,'tenantName',t.name,'subject',m.subject,'displayName',m.display_name,'role',m.role)::text FROM enterprise.member m JOIN enterprise.tenant t ON t.id=m.tenant_id WHERE m.tenant_id=@tenant AND m.subject=@actor
            """),
        EnterpriseAction.Members => new("admin", false, """
            SELECT coalesce(jsonb_agg(to_jsonb(q)),'[]')::text FROM (SELECT subject,display_name AS "displayName",role,active FROM enterprise.member WHERE tenant_id=@tenant AND subject>@after ORDER BY subject LIMIT 100) q
            """),
        EnterpriseAction.SaveMember => new("admin", true, """
            INSERT INTO enterprise.member(tenant_id,subject,display_name,role,active) SELECT @tenant,@subject,@name,@role,@active WHERE @subject<>@actor ON CONFLICT(tenant_id,subject) DO UPDATE SET display_name=excluded.display_name,role=excluded.role,active=excluded.active RETURNING jsonb_build_object('subject',subject,'displayName',display_name,'role',role,'active',active)::text
            """),
        EnterpriseAction.Permissions => new("viewer", false, """
            SELECT jsonb_build_object('role',role,'canRead',true,'canEdit',role IN ('admin','editor'),'canAdmin',role='admin')::text FROM enterprise.member WHERE tenant_id=@tenant AND subject=@actor
            """),
        EnterpriseAction.Organizations => new("viewer", false, """
            SELECT coalesce(jsonb_agg(to_jsonb(q)),'[]')::text FROM (SELECT id,name FROM enterprise.organization WHERE tenant_id=@tenant AND id>@after ORDER BY id LIMIT 100) q
            """),
        EnterpriseAction.CreateOrganization => new("editor", true, """
            INSERT INTO enterprise.organization(tenant_id,id,name) VALUES(@tenant,@id,@name) RETURNING jsonb_build_object('id',id,'name',name)::text
            """),
        EnterpriseAction.Audit => new("admin", false, """
            SELECT coalesce(jsonb_agg(to_jsonb(q)),'[]')::text FROM (SELECT id,actor,action,created_at AS "createdAt" FROM enterprise.audit WHERE tenant_id=@tenant AND id<@before ORDER BY id DESC LIMIT 100) q
            """),
        EnterpriseAction.Settings => new("viewer", false, """
            SELECT jsonb_build_object('locale',coalesce((SELECT value FROM enterprise.setting WHERE tenant_id=@tenant AND key='locale'),'uz'),'reports.enabled',coalesce((SELECT value FROM enterprise.setting WHERE tenant_id=@tenant AND key='reports.enabled'),'true'))::text
            """),
        EnterpriseAction.SaveSetting => new("admin", true, """
            INSERT INTO enterprise.setting(tenant_id,key,value) VALUES(@tenant,@key,@value) ON CONFLICT(tenant_id,key) DO UPDATE SET value=excluded.value RETURNING jsonb_build_object('key',key,'value',value)::text
            """),
        EnterpriseAction.Quota => new("admin", false, """
            SELECT jsonb_build_object('documentLimit',document_limit,'documentCount',document_count,'fileLimitBytes',file_limit_bytes,'fileUsedBytes',file_used_bytes)::text FROM enterprise.quota WHERE tenant_id=@tenant
            """),
        EnterpriseAction.SaveQuota => new("admin", true, """
            UPDATE enterprise.quota SET document_limit=@limit WHERE tenant_id=@tenant AND @limit>=document_count
            RETURNING jsonb_build_object('documentLimit',document_limit,'documentCount',document_count,'fileLimitBytes',file_limit_bytes,'fileUsedBytes',file_used_bytes)::text
            """),
        EnterpriseAction.SaveFileQuota => new("admin", true, """
            UPDATE enterprise.quota SET file_limit_bytes=@limit WHERE tenant_id=@tenant AND @limit>=file_used_bytes
            RETURNING jsonb_build_object('fileLimitBytes',file_limit_bytes,'fileUsedBytes',file_used_bytes)::text
            """),
        EnterpriseAction.RenameOrganization => new("editor", true, """
            UPDATE enterprise.organization SET name=@name WHERE tenant_id=@tenant AND id=@id
            RETURNING jsonb_build_object('id',id,'name',name)::text
            """),
        _ => null
    };
}
