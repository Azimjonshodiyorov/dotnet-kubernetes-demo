using Npgsql;

namespace Demo.Worker.Services.Enterprise;

public sealed class EnterpriseJobs(NpgsqlDataSource dataSource,ILogger<EnterpriseJobs> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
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
