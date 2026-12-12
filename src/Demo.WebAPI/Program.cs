using Demo.Application;
using Demo.Infrastructure;
using Npgsql;
using Prometheus;
using OpenTelemetry.Trace;
var b=WebApplication.CreateBuilder(args);
b.Services.AddSingleton(_=>NpgsqlDataSource.Create(b.Configuration.GetConnectionString("Postgres") ?? throw new InvalidOperationException("Postgres connection required")));
b.Services.AddScoped<ISchoolRepository,PostgresSchools>();
b.Services.AddScoped<Schools>();
b.Services.AddHealthChecks().AddCheck<DatabaseHealth>("postgres",tags:new[]{"ready"});
b.Services.AddOpenTelemetry().WithTracing(t=>{t.AddAspNetCoreInstrumentation();if(!string.IsNullOrEmpty(b.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))t.AddOtlpExporter();});
b.Services.AddControllers(o=>o.Filters.Add<Demo.WebAPI.Filters.ValidationFilter>());
var app=b.Build();
app.UseMiddleware<Demo.WebAPI.Middlewares.RequestIdMiddleware>();
app.UseHttpMetrics();
app.MapMetrics();
app.MapHealthChecks("/health/live",new(){Predicate=_=>false});
app.MapHealthChecks("/health/ready",new(){Predicate=c=>c.Tags.Contains("ready")});
app.MapControllers();
app.Run();

sealed class DatabaseHealth(NpgsqlDataSource db):Microsoft.Extensions.Diagnostics.HealthChecks.IHealthCheck {
 public async Task<Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult> CheckHealthAsync(Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckContext context,CancellationToken cancellationToken=default) {
 try {await using var cmd=db.CreateCommand("SELECT 1 FROM schools LIMIT 1");await cmd.ExecuteScalarAsync(cancellationToken);return Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy();}
 catch(Exception e){return Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Unhealthy("Database unavailable",e);}
 }
}
public partial class Program { }
