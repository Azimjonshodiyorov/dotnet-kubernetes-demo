using System.Security.Claims;
using System.Text.Json;
using Demo.WebAPI.Configuration;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Demo.WebAPI.Authorization;

public static class IdentityExtensions
{
    public const string ReadSchools = "schools.read";
    public const string WriteSchools = "schools.write";

    public static bool IsEnabled(IConfiguration configuration, IHostEnvironment environment)
    {
        var enabled = configuration.GetValue<bool?>("Identity:Enabled")
            ?? !(environment.IsDevelopment() && configuration.GetValue<bool>("Auth:LocalDemo"));

        if (!enabled && !environment.IsDevelopment())
            throw new InvalidOperationException("Authentication is required outside Development.");

        return enabled;
    }

    public static IServiceCollection AddDemoIdentity(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var enabled = IsEnabled(configuration, environment);
        // Identity is canonical; Auth keys remain supported for existing deployments.
        var authority = configuration["Identity:Authority"] ?? configuration["Auth:Authority"];
        var audience = configuration["Identity:Audience"] ?? configuration["Auth:Audience"] ?? "demo-api";

        services.AddOptions<IdentityOptions>().Configure(options =>
        {
            options.Enabled = enabled;
            options.Authority = authority ?? string.Empty;
            options.Audience = audience;
        }).Validate(options => !options.Enabled ||
            (Uri.TryCreate(options.Authority, UriKind.Absolute, out var uri) &&
             (uri.Scheme == Uri.UriSchemeHttps ||
              (environment.IsDevelopment() && uri.Scheme == Uri.UriSchemeHttp)) &&
             !string.IsNullOrWhiteSpace(options.Audience)),
            "A valid identity authority and audience are required.").ValidateOnStart();

        if (enabled)
        {
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority = authority;
                    if (environment.IsDevelopment() && configuration["Identity:MetadataAddress"] is { Length: > 0 } metadata)
                        options.MetadataAddress = metadata;
                    options.Audience = audience;
                    options.RequireHttpsMetadata = !environment.IsDevelopment();
                    options.MapInboundClaims = false;
                    options.Events = new JwtBearerEvents
                    {
                        OnTokenValidated = context =>
                        {
                            if (context.Principal?.Identity is not ClaimsIdentity claims)
                                return Task.CompletedTask;

                            foreach (var role in claims.FindAll("roles").ToArray())
                                claims.AddClaim(new Claim("permission", role.Value));

                            if (claims.FindFirst("realm_access") is { } realm)
                            {
                                try
                                {
                                    using var json = JsonDocument.Parse(realm.Value);
                                    if (json.RootElement.ValueKind == JsonValueKind.Object &&
                                        json.RootElement.TryGetProperty("roles", out var roles) &&
                                        roles.ValueKind == JsonValueKind.Array)
                                    {
                                        foreach (var role in roles.EnumerateArray())
                                            if (role.ValueKind == JsonValueKind.String && role.GetString() is { } value)
                                                claims.AddClaim(new Claim("permission", value));
                                    }
                                }
                                catch (JsonException)
                                {
                                    context.Fail("Invalid realm_access claim.");
                                }
                            }
                            return Task.CompletedTask;
                        }
                    };
                });
        }

        services.AddAuthorization(options =>
        {
            foreach (var permission in new[] { ReadSchools, WriteSchools })
            {
                options.AddPolicy(permission, policy =>
                {
                    if (enabled)
                        policy.RequireAuthenticatedUser().RequireClaim("permission", permission);
                    else
                        policy.RequireAssertion(_ => true);
                });
            }
        });

        return services;
    }
}
