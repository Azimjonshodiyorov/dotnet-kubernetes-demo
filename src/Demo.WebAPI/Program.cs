using Demo.WebAPI.Extensions;
using Demo.WebAPI.Authorization;
using Demo.WebAPI.Middlewares;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Prometheus;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDemoServices(builder.Configuration, builder.Environment);
builder.Services.AddScoped<Demo.WebAPI.Controllers.CatalogQueries>();
builder.Services.AddMcpServer().WithHttpTransport(o => o.Stateless = true)
    .WithTools<Demo.WebAPI.Controllers.CatalogQueries>();
builder.Services.AddHttpClient("analytics", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Analytics:Url"]!);
    client.DefaultRequestHeaders.Add("X-ClickHouse-User", "catalog");
    client.DefaultRequestHeaders.Add("X-ClickHouse-Key", builder.Configuration["Analytics:Password"]);
    client.Timeout = TimeSpan.FromSeconds(8);
});

var identityEnabled = IdentityExtensions.IsEnabled(builder.Configuration, builder.Environment);
var app = builder.Build();

app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();
app.UseRouting();
app.UseMiddleware<RequestAuditMiddleware>();
app.UseHttpMetrics();
if (identityEnabled)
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

var mcp = app.MapMcp("/mcp");
if (identityEnabled) mcp.RequireAuthorization();

var controllers = app.MapControllers();
if (identityEnabled)
    controllers.RequireAuthorization();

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
