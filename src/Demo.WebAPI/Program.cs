using Demo.WebAPI.Extensions;
using Demo.WebAPI.Middlewares;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Prometheus;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDemoServices(builder.Configuration);
builder.Services.AddOpenApi();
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

var localDemo = builder.Environment.IsDevelopment()
    && builder.Configuration.GetValue<bool>("Auth:LocalDemo");
if (!localDemo)
{
    var authority = builder.Configuration["Auth:Authority"];
    var audience = builder.Configuration["Auth:Audience"];
    if (!Uri.TryCreate(authority, UriKind.Absolute, out var issuer)
        || issuer.Scheme != Uri.UriSchemeHttps || string.IsNullOrWhiteSpace(audience))
        throw new InvalidOperationException("Configure HTTPS Auth:Authority and Auth:Audience.");

    builder.Services.AddAuthentication("Bearer").AddJwtBearer(options =>
    {
        options.Authority = authority;
        options.Audience = audience;
        options.MapInboundClaims = false;
        options.TokenValidationParameters.RoleClaimType = "roles";
    });
}

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SchoolWrite", policy =>
    {
        if (localDemo)
            policy.RequireAssertion(_ => true);
        else
            policy.RequireAuthenticatedUser().RequireRole("schools.write");
    });
});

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

if (!localDemo)
    app.UseAuthentication();
app.UseAuthorization();

var mcp = app.MapMcp("/mcp");
if (!localDemo) mcp.RequireAuthorization();

var controllers = app.MapControllers();
if (!localDemo)
    controllers.RequireAuthorization();
if (app.Environment.IsDevelopment())
    app.MapOpenApi();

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
