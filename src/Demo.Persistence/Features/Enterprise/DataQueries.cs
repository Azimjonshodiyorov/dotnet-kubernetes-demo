using Demo.Application.Features.Enterprise;

namespace Demo.Persistence.Features.Enterprise;

public sealed partial class EnterpriseStore
{
    private static Operation? Data(EnterpriseAction action) => action switch
    {
        EnterpriseAction.Reports => new("viewer", false, """
            SELECT jsonb_build_object('organizations',(SELECT count(*) FROM enterprise.organization WHERE tenant_id=@tenant),'documents',(SELECT count(*) FROM enterprise.document WHERE tenant_id=@tenant),'approved',(SELECT count(*) FROM enterprise.document WHERE tenant_id=@tenant AND status='approved'))::text
            """),
        EnterpriseAction.Search => new("viewer", false, """
            SELECT coalesce(jsonb_agg(to_jsonb(q)),'[]')::text FROM (SELECT id,name AS title,'organization' AS kind FROM enterprise.organization WHERE tenant_id=@tenant AND strpos(lower(name),lower(@query))>0 UNION ALL SELECT id,title,'document' FROM enterprise.document WHERE tenant_id=@tenant AND strpos(lower(title),lower(@query))>0 ORDER BY title,id LIMIT 50) q
            """),
        EnterpriseAction.Localization => new("viewer", false, """
            SELECT jsonb_build_object('locale',locale,'labels',CASE locale WHEN 'ru' THEN '{"organizations":"Организации","documents":"Документы","reports":"Отчёты"}'::jsonb WHEN 'en' THEN '{"organizations":"Organizations","documents":"Documents","reports":"Reports"}'::jsonb ELSE '{"organizations":"Tashkilotlar","documents":"Hujjatlar","reports":"Hisobotlar"}'::jsonb END)::text FROM (SELECT coalesce((SELECT value FROM enterprise.setting WHERE tenant_id=@tenant AND key='locale'),'uz') AS locale) q
            """),
        EnterpriseAction.ImportOrganizations => new("editor", true, """
            WITH inserted AS (INSERT INTO enterprise.organization(tenant_id,id,name) SELECT @tenant,gen_random_uuid(),name FROM unnest(@names) AS v(name) ON CONFLICT(tenant_id,name) DO NOTHING RETURNING id) SELECT jsonb_build_object('inserted',count(*))::text FROM inserted
            """),
        EnterpriseAction.ExportOrganizations => new("viewer", false, """
            SELECT coalesce(jsonb_agg(to_jsonb(q)),'[]')::text FROM (SELECT id,name FROM enterprise.organization WHERE tenant_id=@tenant AND id>@after ORDER BY id LIMIT 100) q
            """),
        EnterpriseAction.Dashboard => new("viewer", false, """
            SELECT jsonb_build_object('organizations',(SELECT count(*) FROM enterprise.organization WHERE tenant_id=@tenant),'documents',(SELECT count(*) FROM enterprise.document WHERE tenant_id=@tenant),'unread',(SELECT count(*) FROM enterprise.notification WHERE tenant_id=@tenant AND recipient=@actor AND read_at IS NULL),'pendingJobs',(SELECT count(*) FROM enterprise.job WHERE tenant_id=@tenant AND status='pending'))::text
            """),
        _ => null
    };
}
