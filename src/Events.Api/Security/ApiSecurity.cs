using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace Events.Api.Security;

/// <summary>Registers the service's validated bearer authentication and named policies.</summary>
public static class ApiSecurity
{
    /// <summary>Registers authentication; absent provider configuration rejects protected access.</summary>
    public static IServiceCollection AddApiSecurity(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IConfiguration>((options, configuration) =>
            {
                var authority = configuration["Auth:Authority"]?.Trim();
                var audience = configuration["Auth:Audience"]?.Trim();
                options.MapInboundClaims = false;
                options.RequireHttpsMetadata = true;
                options.IncludeErrorDetails = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    RequireSignedTokens = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "sub",
                    RoleClaimType = "user_role"
                };
                if (string.IsNullOrWhiteSpace(authority) && string.IsNullOrWhiteSpace(audience))
                {
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            context.Fail("Authentication provider is not configured.");
                            return Task.CompletedTask;
                        }
                    };
                    return;
                }

                if (!Uri.TryCreate(authority, UriKind.Absolute, out var issuerUri) ||
                    issuerUri.Scheme != Uri.UriSchemeHttps ||
                    !string.IsNullOrEmpty(issuerUri.UserInfo) ||
                    !string.IsNullOrEmpty(issuerUri.Query) ||
                    !string.IsNullOrEmpty(issuerUri.Fragment) ||
                    string.IsNullOrWhiteSpace(audience))
                {
                    throw new InvalidOperationException(
                        "Auth:Authority must be an absolute HTTPS issuer URL and Auth:Audience must be nonblank. Configure both or leave both blank.");
                }

                options.Authority = authority;
                options.Audience = audience;
            })
            .ValidateOnStart();

        services.AddAuthorizationBuilder()
            .AddPolicy("EventsRead", policy => ConfigurePolicy(policy, "student", "organizer", "staff"))
            .AddPolicy("EventsWrite", policy => ConfigurePolicy(policy, "organizer", "staff"));
        return services;
    }

    private static void ConfigurePolicy(AuthorizationPolicyBuilder policy, params string[] roles)
    {
        policy.RequireAuthenticatedUser()
            .RequireAssertion(context => !string.IsNullOrWhiteSpace(context.User.FindFirst("sub")?.Value))
            .RequireClaim("user_role", roles);
    }
}
