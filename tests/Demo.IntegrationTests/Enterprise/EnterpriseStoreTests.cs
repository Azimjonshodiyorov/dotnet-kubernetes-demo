using Demo.Application.Features.Enterprise;
using Demo.Persistence.Features.Enterprise;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Demo.IntegrationTests.Enterprise;

public sealed class EnterpriseStoreTests
{
    [Fact]
    public async Task TenantWorkflowAndQuotaAreEnforced()
    {
        await using var database=new PostgreSqlBuilder().WithImage("postgres:16").Build();
        await database.StartAsync();
        await using var source=NpgsqlDataSource.Create(database.GetConnectionString());
        await using(var migration=source.CreateCommand(await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory,"005_enterprise.sql"))))
            await migration.ExecuteNonQueryAsync();
        var tenantA=Guid.NewGuid();var tenantB=Guid.NewGuid();
        await using(var seed=source.CreateCommand("""
            INSERT INTO enterprise.tenant(id,name) VALUES(@a,'A'),(@b,'B');
            INSERT INTO enterprise.member(tenant_id,subject,display_name,role) VALUES
              (@a,'admin','Admin','admin'),(@a,'editor','Editor','editor'),(@b,'other','Other','admin');
            INSERT INTO enterprise.quota(tenant_id,document_limit) VALUES(@a,1),(@b,1);
            """))
        {
            seed.Parameters.AddWithValue("a",tenantA);seed.Parameters.AddWithValue("b",tenantB);
            await seed.ExecuteNonQueryAsync();
        }
        var store=new EnterpriseStore(source);
        var editor=new EnterpriseScope(tenantA,"editor");
        var admin=new EnterpriseScope(tenantA,"admin");
        var other=new EnterpriseScope(tenantB,"other");
        var token=TestContextToken();
        static Dictionary<string,object> Args(params (string,object)[] p)=>p.ToDictionary(x=>x.Item1,x=>x.Item2);
        var id=Guid.NewGuid();
        await store.ExecuteAsync(editor,EnterpriseAction.CreateDocument,Args(("id",id),("title","Test")),token);
        var quota=await Assert.ThrowsAsync<EnterpriseException>(()=>store.ExecuteAsync(editor,EnterpriseAction.CreateDocument,Args(("id",Guid.NewGuid()),("title","Second")),token));
        Assert.Equal(409,quota.Status);
        var inaccessible=await store.ExecuteAsync(other,EnterpriseAction.Documents,Args(("after",Guid.Empty)),token);
        Assert.Equal(0,inaccessible.GetArrayLength());
        var cross=await Assert.ThrowsAsync<EnterpriseException>(()=>store.ExecuteAsync(new(tenantB,"editor"),EnterpriseAction.Identity,Args(),token));
        Assert.Equal(403,cross.Status);
        await store.ExecuteAsync(editor,EnterpriseAction.SubmitDocument,Args(("id",id),("version",1)),token);
        var denied=await Assert.ThrowsAsync<EnterpriseException>(()=>store.ExecuteAsync(editor,EnterpriseAction.DecideDocument,Args(("id",id),("version",2),("decision","approved")),token));
        Assert.Equal(403,denied.Status);
        var result=await store.ExecuteAsync(admin,EnterpriseAction.DecideDocument,Args(("id",id),("version",2),("decision","approved")),token);
        Assert.Equal("approved",result.GetProperty("status").GetString());
        var stale=await Assert.ThrowsAsync<EnterpriseException>(()=>store.ExecuteAsync(admin,EnterpriseAction.DecideDocument,Args(("id",id),("version",2),("decision","rejected")),token));
        Assert.Equal(409,stale.Status);
        var audit=await store.ExecuteAsync(admin,EnterpriseAction.Audit,Args(("before",long.MaxValue)),token);
        Assert.Equal(3,audit.GetArrayLength());
    }
    private static CancellationToken TestContextToken()=>CancellationToken.None;
}
