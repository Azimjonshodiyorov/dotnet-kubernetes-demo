using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Demo.Worker.Services.Enterprise;

public sealed class EnterpriseJobs([FromKeyedServices("enterprise-jobs")] NpgsqlDataSource dataSource,ILogger<EnterpriseJobs> logger,IHostEnvironment environment) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!environment.IsDevelopment())
        {
            await using var guard=dataSource.CreateCommand("""
                SELECT NOT (rolsuper OR rolbypassrls OR rolcreaterole)
                  AND pg_has_role(current_user,'enterprise_jobs','USAGE')
                  AND NOT pg_has_role(current_user,'enterprise_api','MEMBER')
                FROM pg_roles WHERE rolname=current_user
                """);
            if (await guard.ExecuteScalarAsync(stoppingToken) is not true)
                throw new InvalidOperationException("A restricted EnterpriseJobs runtime role is required.");
        }
        while(!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var command=dataSource.CreateCommand("""
                    WITH next_job AS (
                        SELECT tenant_id,id FROM enterprise.job
                        WHERE status='pending' ORDER BY created_at,tenant_id,id LIMIT 1 FOR UPDATE SKIP LOCKED
                    )
                    UPDATE enterprise.job j SET status='completed',completed_at=now(),
                        result=jsonb_build_object('documents',(SELECT count(*) FROM enterprise.document d WHERE d.tenant_id=j.tenant_id),
                        'organizations',(SELECT count(*) FROM enterprise.organization o WHERE o.tenant_id=j.tenant_id))
                    FROM next_job n WHERE j.tenant_id=n.tenant_id AND j.id=n.id
                    """);
                var affected=await command.ExecuteNonQueryAsync(stoppingToken);
                if(affected==0) await Task.Delay(TimeSpan.FromSeconds(2),stoppingToken);
            }
            catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested) { break; }
            catch(Exception error)
            {
                logger.LogWarning("Enterprise job query failed: {ErrorType}",error.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(5),stoppingToken);
            }
        }
    }
}
