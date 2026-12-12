using Demo.Application.Features.Enterprise;

namespace Demo.Persistence.Features.Enterprise;

public sealed partial class EnterpriseStore
{
    private static Operation? Notifications(EnterpriseAction action) => action switch
    {
        EnterpriseAction.Notifications => new("viewer", false, """
            SELECT coalesce(jsonb_agg(to_jsonb(q)),'[]')::text FROM (SELECT id,message,created_at AS "createdAt",read_at AS "readAt" FROM enterprise.notification WHERE tenant_id=@tenant AND recipient=@actor AND id>@after ORDER BY id LIMIT 100) q
            """),
        EnterpriseAction.SendNotification => new("admin", true, """
            INSERT INTO enterprise.notification(tenant_id,id,recipient,message) SELECT @tenant,@id,subject,@message FROM enterprise.member WHERE tenant_id=@tenant AND subject=@recipient AND active RETURNING jsonb_build_object('id',id)::text
            """),
        EnterpriseAction.ReadNotification => new("viewer", true, """
            UPDATE enterprise.notification SET read_at=coalesce(read_at,now()) WHERE tenant_id=@tenant AND id=@id AND recipient=@actor RETURNING jsonb_build_object('id',id,'readAt',read_at)::text
            """),
        _ => null
    };
}
