using System.Security.Claims;
using System.Text.Json;
using Demo.WebAPI.Configuration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

namespace Demo.WebAPI.Authorization;

public static class IdentityExtensions
{
    public const string ReadSchools = "schools.read";
    public const string WriteSchools = "schools.write";

    public static IServiceCollection AddDemoIdentity(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var identity = configuration.GetSection(IdentityOptions.SectionName)
            .Get<IdentityOptions>() ?? new IdentityOptions();

        // Authsiz ishlash faqat izolyatsiyalangan Development laboratoriyasi uchun.
        if (!identity.Enabled && !environment.IsDevelopment())
        {
            throw new InvalidOperationException("Authentication is required outside Development.");
        }

        services.AddOptions<IdentityOptions>()
            .BindConfiguration(IdentityOptions.SectionName)
            .Validate(options => !options.Enabled ||
                (Uri.TryCreate(options.Authority, UriKind.Absolute, out var uri) &&
                 (environment.IsDevelopment() || uri.Scheme == Uri.UriSchemeHttps) &&
                 !string.IsNullOrWhiteSpace(options.Audience)),
                "A valid identity authority and audience are required.")
            .ValidateOnStart();

        if (!identity.Enabled)
        {
            services.AddAuthorization(options =>
            {
                options.AddPolicy(ReadSchools, policy => policy.RequireAssertion(_ => true));
                options.AddPolicy(WriteSchools, policy => policy.RequireAssertion(_ => true));
            });

            return services;
        }

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = identity.Authority;
                options.Audience = identity.Audience;
                options.RequireHttpsMetadata = !environment.IsDevelopment();
                options.MapInboundClaims = false;
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        if (context.Principal?.Identity is ClaimsIdentity claims &&
                            claims.FindFirst("realm_access") is { } realm)
                        {
                            using var json = JsonDocument.Parse(realm.Value);
                            if (json.RootElement.TryGetProperty("roles", out var roles))
                            {
                                foreach (var role in roles.EnumerateArray())
                                {
                                    if (role.GetString() is { } value)
                                    {
                                        claims.AddClaim(new Claim("permission", value));
                                    }
                                }
                            }
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();

            options.AddPolicy(ReadSchools, policy =>
                policy.RequireAuthenticatedUser().RequireClaim("permission", ReadSchools));

            options.AddPolicy(WriteSchools, policy =>
                policy.RequireAuthenticatedUser().RequireClaim("permission", WriteSchools));
        });

        return services;
    }
}
