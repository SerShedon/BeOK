using System.Security.Claims;
using System.Text.Json;
using BeOk.Energy.Api.Configuration;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using BeOkAuthOptions = BeOk.Energy.Api.Configuration.AuthenticationOptions;

namespace BeOk.Energy.Api.Extensions;

public static class AuthenticationExtensions
{
    public const string TestScheme = "Test";
    public const string DevScheme = "Dev";

    public static IServiceCollection AddBeOkAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddHttpContextAccessor();

        var authOptions = configuration
            .GetSection(BeOkAuthOptions.SectionName)
            .Get<BeOkAuthOptions>() ?? new BeOkAuthOptions();

        services
            .AddOptions<BeOkAuthOptions>()
            .BindConfiguration(BeOkAuthOptions.SectionName)
            .ValidateOnStart();

        services.AddAuthorizationBuilder()
            .AddPolicy(authOptions.PolicyName, policy =>
                policy.RequireAuthenticatedUser().RequireRole(authOptions.RequiredRole));

        if (environment.IsEnvironment("Testing"))
        {
            services
                .AddAuthentication(TestScheme)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestScheme, _ => { });
            return services;
        }

        if (!authOptions.Enabled)
        {
            services
                .AddAuthentication(DevScheme)
                .AddScheme<AuthenticationSchemeOptions, DevAuthHandler>(DevScheme, _ => { });
            return services;
        }

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = false;
                options.Audience = authOptions.Audience;

                if (!string.IsNullOrWhiteSpace(authOptions.MetadataAddress))
                {
                    options.MetadataAddress = authOptions.MetadataAddress;
                }
                else if (!string.IsNullOrWhiteSpace(authOptions.Authority))
                {
                    options.Authority = authOptions.Authority;
                }

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = !string.IsNullOrWhiteSpace(authOptions.Authority),
                    ValidIssuer = authOptions.Authority,
                    ValidateAudience = !string.IsNullOrWhiteSpace(authOptions.Audience),
                    ValidAudience = authOptions.Audience,
                    ValidateLifetime = true,
                    NameClaimType = "preferred_username",
                    RoleClaimType = ClaimTypes.Role,
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        MapRealmRoles(context.Principal);
                        return Task.CompletedTask;
                    },
                };
            });

        return services;
    }

    /// <summary>
    /// Keycloak puts realm roles in a <c>realm_access</c> JSON claim; project them to role claims
    /// so <c>RequireRole</c> works.
    /// </summary>
    private static void MapRealmRoles(ClaimsPrincipal? principal)
    {
        if (principal?.Identity is not ClaimsIdentity identity)
        {
            return;
        }

        var realmAccess = principal.FindFirst("realm_access")?.Value;
        if (string.IsNullOrWhiteSpace(realmAccess))
        {
            return;
        }

        try
        {
            using var document = JsonDocument.Parse(realmAccess);
            if (!document.RootElement.TryGetProperty("roles", out var roles) ||
                roles.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            foreach (var role in roles.EnumerateArray())
            {
                var value = role.GetString();
                if (!string.IsNullOrWhiteSpace(value) &&
                    !identity.HasClaim(ClaimTypes.Role, value))
                {
                    identity.AddClaim(new Claim(ClaimTypes.Role, value));
                }
            }
        }
        catch (JsonException)
        {
            // Ignore malformed claim; token signature/issuer are already validated.
        }
    }
}

/// <summary>
/// Test-only scheme: authenticates every request as a fixed user so API tests need no
/// identity provider. <c>X-Test-User</c> changes the subject; <c>X-Test-Anonymous: true</c>
/// produces an anonymous (unauthenticated) request to assert 401 behavior.
/// </summary>
public sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        System.Text.Encodings.Web.UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Request.Headers.TryGetValue("X-Test-Anonymous", out var anonymous) &&
            string.Equals(anonymous, "true", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var subject = Request.Headers.TryGetValue("X-Test-User", out var user) && !string.IsNullOrWhiteSpace(user)
            ? user.ToString()
            : "test-user";

        return Task.FromResult(AuthenticateResult.Success(BuildTicket(Scheme.Name, subject)));
    }

    private static AuthenticationTicket BuildTicket(string scheme, string subject)
    {
        var claims = new[]
        {
            new Claim("sub", subject),
            new Claim("preferred_username", subject),
            new Claim(ClaimTypes.Name, subject),
            new Claim(ClaimTypes.Role, "user"),
        };
        var identity = new ClaimsIdentity(claims, scheme);
        return new AuthenticationTicket(new ClaimsPrincipal(identity), scheme);
    }
}

/// <summary>
/// Development-only scheme used when <c>Authentication:Enabled=false</c> (local run without
/// Keycloak). Authenticates as a fixed local user.
/// </summary>
public sealed class DevAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public DevAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        System.Text.Encodings.Web.UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var claims = new[]
        {
            new Claim("sub", "local-dev"),
            new Claim("preferred_username", "local-dev"),
            new Claim(ClaimTypes.Name, "local-dev"),
            new Claim(ClaimTypes.Role, "user"),
        };
        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
