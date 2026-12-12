using Demo.WebAPI.Extensions;
using Demo.WebAPI.Middlewares;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Prometheus;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDemoServices(builder.Configuration, builder.Environment);

var app = builder.Build();

app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();
app.UseRouting();
app.UseMiddleware<RequestAuditMiddleware>();
app.UseHttpMetrics();
if (app.Configuration.GetValue("Identity:Enabled", true))
{
    app.UseAuthentication();
}

app.UseRateLimiter();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.MapControllers();

app.MapMetrics().DisableRateLimiting().AllowAnonymous();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
}).DisableRateLimiting().AllowAnonymous();

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
}).DisableRateLimiting().AllowAnonymous();

app.Run();

public partial class Program
{
}
