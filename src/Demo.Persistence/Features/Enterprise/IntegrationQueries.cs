using Demo.Application.Features.Enterprise;

namespace Demo.Persistence.Features.Enterprise;

public sealed partial class EnterpriseStore
{
    private static Operation? Integration(EnterpriseAction action) => action switch
    {
        EnterpriseAction.IntegrationEvents => new("admin", false, """
            SELECT coalesce(jsonb_agg(to_jsonb(q)),'[]')::text FROM (SELECT id,event_key AS "eventKey",created_at AS "createdAt" FROM enterprise.integration_event WHERE tenant_id=@tenant AND id>@after ORDER BY id LIMIT 100) q
            """),
        EnterpriseAction.ReceiveEvent => new("admin", true, """
            INSERT INTO enterprise.integration_event(tenant_id,id,event_key,payload) VALUES(@tenant,@id,@key,CAST(@payload AS jsonb)) ON CONFLICT(tenant_id,event_key) DO UPDATE SET event_key=excluded.event_key WHERE enterprise.integration_event.payload=excluded.payload RETURNING jsonb_build_object('id',id,'eventKey',event_key)::text
            """),
        EnterpriseAction.Jobs => new("viewer", false, """
            SELECT coalesce(jsonb_agg(to_jsonb(q)),'[]')::text FROM (SELECT id,kind,status,created_at AS "createdAt",completed_at AS "completedAt",result FROM enterprise.job WHERE tenant_id=@tenant AND id>@after ORDER BY id LIMIT 100) q
            """),
        EnterpriseAction.EnqueueJob => new("admin", true, """
            INSERT INTO enterprise.job(tenant_id,id,kind) VALUES(@tenant,@id,'summary') RETURNING jsonb_build_object('id',id,'status',status)::text
            """),
        EnterpriseAction.Files => new("viewer", false, """
            SELECT coalesce(jsonb_agg(to_jsonb(q)),'[]')::text FROM (SELECT id,name,octet_length(data) AS size,created_at AS "createdAt" FROM enterprise.stored_file WHERE tenant_id=@tenant AND id>@after ORDER BY id LIMIT 100) q
            """),
        EnterpriseAction.UploadFile => new("editor", true, """
            WITH reserved AS (UPDATE enterprise.quota SET file_used_bytes=file_used_bytes+octet_length(@data) WHERE tenant_id=@tenant AND file_used_bytes+octet_length(@data)<=file_limit_bytes RETURNING tenant_id) INSERT INTO enterprise.stored_file(tenant_id,id,name,data) SELECT tenant_id,@id,@name,@data FROM reserved RETURNING jsonb_build_object('id',id,'name',name,'size',octet_length(data))::text
            """),
        EnterpriseAction.DownloadFile => new("viewer", false, """
            SELECT jsonb_build_object('name',name,'data',encode(data,'base64'))::text FROM enterprise.stored_file WHERE tenant_id=@tenant AND id=@id
            """),
        EnterpriseAction.ArchiveFileRequested => new("admin", false, """
            SELECT jsonb_build_object('tenantId',tenant_id,'data',encode(data,'base64'))::text
            FROM enterprise.stored_file WHERE tenant_id=@tenant AND id=@id
            """),
        EnterpriseAction.DeleteFile => new("admin", true, """
            WITH removed AS (DELETE FROM enterprise.stored_file WHERE tenant_id=@tenant AND id=@id RETURNING octet_length(data) AS size),
            released AS (UPDATE enterprise.quota SET file_used_bytes=file_used_bytes-removed.size FROM removed WHERE tenant_id=@tenant RETURNING file_used_bytes)
            SELECT jsonb_build_object('deleted',true,'fileUsedBytes',file_used_bytes)::text FROM released
            """),
        _ => null
    };
}
