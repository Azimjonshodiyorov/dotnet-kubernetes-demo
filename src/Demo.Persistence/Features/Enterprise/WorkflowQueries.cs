using Demo.Application.Features.Enterprise;

namespace Demo.Persistence.Features.Enterprise;

public sealed partial class EnterpriseStore
{
    private static Operation? Workflow(EnterpriseAction action) => action switch
    {
        EnterpriseAction.Documents => new("viewer", false, """
            SELECT coalesce(jsonb_agg(to_jsonb(q)),'[]')::text FROM (SELECT id,title,status,version,created_by AS "createdBy",decided_by AS "decidedBy" FROM enterprise.document WHERE tenant_id=@tenant AND id>@after ORDER BY id LIMIT 100) q
            """),
        EnterpriseAction.CreateDocument => new("editor", true, """
            WITH reserved AS (UPDATE enterprise.quota SET document_count=document_count+1 WHERE tenant_id=@tenant AND document_count<document_limit RETURNING tenant_id) INSERT INTO enterprise.document(tenant_id,id,title,created_by) SELECT tenant_id,@id,@title,@actor FROM reserved RETURNING jsonb_build_object('id',id,'title',title,'status',status,'version',version)::text
            """),
        EnterpriseAction.SubmitDocument => new("editor", true, """
            UPDATE enterprise.document SET status='submitted',version=version+1 WHERE tenant_id=@tenant AND id=@id AND created_by=@actor AND status='draft' AND version=@version RETURNING jsonb_build_object('id',id,'status',status,'version',version)::text
            """),
        EnterpriseAction.DecideDocument => new("admin", true, """
            UPDATE enterprise.document SET status=@decision,decided_by=@actor,version=version+1 WHERE tenant_id=@tenant AND id=@id AND created_by<>@actor AND status='submitted' AND version=@version RETURNING jsonb_build_object('id',id,'status',status,'version',version)::text
            """),
        EnterpriseAction.DocumentHistory => new("viewer", false, """
            SELECT coalesce(jsonb_agg(to_jsonb(q)),'[]')::text FROM
            (SELECT version,status,actor,created_at AS "createdAt" FROM enterprise.document_history
             WHERE tenant_id=@tenant AND document_id=@id AND version>@after ORDER BY version LIMIT 100) q
            """),
        _ => null
    };
}
