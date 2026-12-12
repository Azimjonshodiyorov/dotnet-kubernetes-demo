using Demo.WebAPI.Extensions;
using Demo.WebAPI.Middlewares;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDemoServices(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();
app.UseRouting();
app.UseHttpMetrics();
app.UseRateLimiter();

app.MapControllers();

app.MapMetrics().DisableRateLimiting();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
}).DisableRateLimiting();

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
}).DisableRateLimiting();

app.Run();

public partial class Program
{
}
