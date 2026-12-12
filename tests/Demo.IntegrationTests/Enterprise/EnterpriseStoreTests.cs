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
        await using var database = new PostgreSqlBuilder("postgres:16").Build();
        await database.StartAsync();
        await using var source = NpgsqlDataSource.Create(database.GetConnectionString());
        foreach (var file in new[] { "005_enterprise.sql", "006_enterprise_rls.sql", "007_enterprise_module_limits.sql" })
        {
            await using var migration = source.CreateCommand(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, file)));
            await migration.ExecuteNonQueryAsync();
        }
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        await using (var seed = source.CreateCommand("""
            INSERT INTO enterprise.tenant(id,name) VALUES(@a,'A'),(@b,'B');
            INSERT INTO enterprise.member(tenant_id,subject,display_name,role) VALUES
              (@a,'admin','Admin','admin'),(@a,'editor','Editor','editor'),(@b,'other','Other','admin');
            INSERT INTO enterprise.quota(tenant_id,document_limit) VALUES(@a,1),(@b,1);
            """))
        {
            seed.Parameters.AddWithValue("a", tenantA);
            seed.Parameters.AddWithValue("b", tenantB);
            await seed.ExecuteNonQueryAsync();
        }
        var store = new EnterpriseStore(source);
        var editor = new EnterpriseScope(tenantA, "editor");
        var admin = new EnterpriseScope(tenantA, "admin");
        var other = new EnterpriseScope(tenantB, "other");
        var token = TestContextToken();
        static Dictionary<string, object> Args(params (string, object)[] p) => p.ToDictionary(x => x.Item1, x => x.Item2);
        var id = Guid.NewGuid();
        await store.ExecuteAsync(editor, EnterpriseAction.CreateDocument, Args(("id", id), ("title", "Test")), token);
        var quota = await Assert.ThrowsAsync<EnterpriseException>(() => store.ExecuteAsync(editor, EnterpriseAction.CreateDocument, Args(("id", Guid.NewGuid()), ("title", "Second")), token));
        Assert.Equal(409, quota.Status);
        var inaccessible = await store.ExecuteAsync(other, EnterpriseAction.Documents, Args(("after", Guid.Empty)), token);
        Assert.Equal(0, inaccessible.GetArrayLength());
        var cross = await Assert.ThrowsAsync<EnterpriseException>(() => store.ExecuteAsync(new(tenantB, "editor"), EnterpriseAction.Identity, Args(), token));
        Assert.Equal(403, cross.Status);
        await store.ExecuteAsync(editor, EnterpriseAction.SubmitDocument, Args(("id", id), ("version", 1)), token);
        var denied = await Assert.ThrowsAsync<EnterpriseException>(() => store.ExecuteAsync(editor, EnterpriseAction.DecideDocument, Args(("id", id), ("version", 2), ("decision", "approved")), token));
        Assert.Equal(403, denied.Status);
        var result = await store.ExecuteAsync(admin, EnterpriseAction.DecideDocument, Args(("id", id), ("version", 2), ("decision", "approved")), token);
        Assert.Equal("approved", result.GetProperty("status").GetString());
        var stale = await Assert.ThrowsAsync<EnterpriseException>(() => store.ExecuteAsync(admin, EnterpriseAction.DecideDocument, Args(("id", id), ("version", 2), ("decision", "rejected")), token));
        Assert.Equal(409, stale.Status);
        var audit = await store.ExecuteAsync(admin, EnterpriseAction.Audit, Args(("before", long.MaxValue)), token);
        Assert.Equal(3, audit.GetArrayLength());
        var history = await store.ExecuteAsync(editor, EnterpriseAction.DocumentHistory, Args(("id", id), ("after", 0)), token);
        Assert.Equal(3, history.GetArrayLength());
        Assert.Equal("approved", history[2].GetProperty("status").GetString());
        var foreignHistory = await store.ExecuteAsync(other, EnterpriseAction.DocumentHistory, Args(("id", id), ("after", 0)), token);
        Assert.Equal(0, foreignHistory.GetArrayLength());
        await store.ExecuteAsync(admin, EnterpriseAction.SaveFileQuota, Args(("limit", 3L)), token);
        var fileId = Guid.NewGuid();
        await store.ExecuteAsync(editor, EnterpriseAction.UploadFile, Args(("id", fileId), ("name", "a.txt"), ("data", new byte[] { 1, 2, 3 })), token);
        var over = await Assert.ThrowsAsync<EnterpriseException>(() => store.ExecuteAsync(editor, EnterpriseAction.UploadFile, Args(("id", Guid.NewGuid()), ("name", "b.txt"), ("data", new byte[] { 4 })), token));
        Assert.Equal(409, over.Status);

        var fileArgs = Args(("id", fileId));
        var forbidden = await Assert.ThrowsAsync<EnterpriseException>(() =>
            store.ExecuteAsync(editor, EnterpriseAction.ArchiveFileRequested, fileArgs, token));
        Assert.Equal(403, forbidden.Status);
        var invisible = await Assert.ThrowsAsync<EnterpriseException>(() =>
            store.ExecuteAsync(other, EnterpriseAction.ArchiveFileRequested, fileArgs, token));
        Assert.Equal(404, invisible.Status);
        var archive = await store.ExecuteAsync(admin, EnterpriseAction.ArchiveFileRequested, fileArgs, token);
        Assert.Equal(tenantA, archive.GetProperty("tenantId").GetGuid());
        Assert.Equal("AQID", archive.GetProperty("data").GetString());
        var auditLog = await store.ExecuteAsync(admin, EnterpriseAction.Audit, Args(("before", long.MaxValue)), token);
        Assert.Equal("ArchiveFileRequested", auditLog[0].GetProperty("action").GetString());

        await store.ExecuteAsync(admin, EnterpriseAction.DeleteFile, Args(("id", fileId)), token);
        var limits = await store.ExecuteAsync(admin, EnterpriseAction.Quota, Args(), token);
        Assert.Equal(0L, limits.GetProperty("fileUsedBytes").GetInt64());

        await store.ExecuteAsync(admin, EnterpriseAction.SaveQuota, Args(("limit", 2)), token);
        await store.ExecuteAsync(editor, EnterpriseAction.CreateDocument,
            Args(("id", Guid.NewGuid()), ("title", "Second")), token);
        var shrink = await Assert.ThrowsAsync<EnterpriseException>(() =>
            store.ExecuteAsync(admin, EnterpriseAction.SaveQuota, Args(("limit", 1)), token));
        Assert.Equal(409, shrink.Status);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            store.ExecuteAsync(admin, EnterpriseAction.Identity, Args(("Tenant", tenantB)), token));

        await store.ExecuteAsync(admin, EnterpriseAction.SaveSetting,
            Args(("key", "reports.enabled"), ("value", "false")), token);
        foreach (var action in new[] { EnterpriseAction.Reports, EnterpriseAction.EnqueueJob, EnterpriseAction.Jobs })
        {
            var disabled = await Assert.ThrowsAsync<EnterpriseException>(() =>
                store.ExecuteAsync(admin, action, Args(("after", Guid.Empty), ("id", Guid.NewGuid())), token));
            Assert.Equal(403, disabled.Status);
        }
        var enabled = await store.ExecuteAsync(other, EnterpriseAction.Reports, Args(), token);
        Assert.Equal(0, enabled.GetProperty("documents").GetInt32());
    }
    private static CancellationToken TestContextToken() => CancellationToken.None;
}
