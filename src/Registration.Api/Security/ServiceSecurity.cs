using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace Registration.Api.Security;

public static class ServiceSecurity
{
    public const string AccessPolicy = "registration.access";
    private static readonly string[] MemberRoles = ["student", "organizer", "staff"];
    private static readonly string[] StaffRoles = ["organizer", "staff"];
    private static readonly IReadOnlyDictionary<string, string[]> Operations =
        new Dictionary<string, string[]>
        {
            ["registration.read"] = MemberRoles,
            ["registration.write"] = MemberRoles,
            ["registration.manage"] = StaffRoles
        };

    public static IServiceCollection AddServiceSecurity(this IServiceCollection services, IConfiguration config)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            var authority = config["Auth:Authority"]?.Trim().TrimEnd('/');
            var audience = config["Auth:Audience"]?.Trim();
            var configured = Uri.TryCreate(authority, UriKind.Absolute, out var uri)
                && uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrWhiteSpace(audience);
            if (configured)
            {
                options.Authority = authority;
                options.Audience = audience;
            }
            options.MapInboundClaims = false;
            options.RequireHttpsMetadata = true;
            options.IncludeErrorDetails = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                RequireSignedTokens = true,
                ValidateIssuerSigningKey = true,
                ValidateIssuer = true,
                ValidIssuer = configured ? authority : null,
                ValidateAudience = true,
                ValidAudience = configured ? audience : null,
                ValidateLifetime = true,
                RequireExpirationTime = true,
                ClockSkew = TimeSpan.FromSeconds(30),
                NameClaimType = "sub",
                RoleClaimType = "user_role"
            };
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    // Health remains public; missing setup never enables protected access.
                    if (!configured) context.Fail("Authentication provider is not configured.");
                    return Task.CompletedTask;
                }
            };
        });

        services.AddAuthorization(options =>
        {
            // New endpoints must explicitly opt out or choose their operation policy.
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .RequireAssertion(context => HasIdentity(context.User) && HasRole(context.User, MemberRoles))
                .Build();
            options.AddPolicy(AccessPolicy, policy => policy.RequireAuthenticatedUser()
                .RequireAssertion(context => HasIdentity(context.User) && HasRole(context.User, MemberRoles)));
            foreach (var (permission, roles) in Operations)
            {
                options.AddPolicy(permission, policy => policy.RequireAuthenticatedUser()
                    .RequireAssertion(context => HasIdentity(context.User) && HasRole(context.User, roles)));
            }
        });
        return services;
    }

    public static string[] GetAllowedOperations(ClaimsPrincipal user) =>
        HasIdentity(user)
            ? Operations.Where(operation => HasRole(user, operation.Value)).Select(operation => operation.Key).ToArray()
            : [];

    private static bool HasIdentity(ClaimsPrincipal user)
    {
        var subjects = user.FindAll("sub").ToArray();
        return user.Identity?.IsAuthenticated == true && subjects.Length == 1
            && Guid.TryParse(subjects[0].Value, out var id) && id != Guid.Empty;
    }

    private static bool HasRole(ClaimsPrincipal user, string[] allowedRoles)
    {
        // Reject ambiguous roles; do not inspect user-editable user_metadata.
        var roles = user.FindAll("user_role").ToArray();
        return roles.Length == 1 && allowedRoles.Contains(roles[0].Value, StringComparer.Ordinal);
    }
}
