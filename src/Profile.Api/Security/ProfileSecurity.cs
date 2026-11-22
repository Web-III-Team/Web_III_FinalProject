using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace Profile.Api.Security;

/// <summary>Bearer authentication and authorization policies for the Profile API.</summary>
public static class ProfileSecurity
{
    /// <summary>Authenticated, with a single GUID <c>sub</c> that equals the route <c>{userId}</c>.</summary>
    public const string ProfileOwnerPolicy = "ProfileOwner";

    /// <summary>Registers JWT validation against the configured Supabase issuer and the named policies.</summary>
    public static IServiceCollection AddProfileSecurity(this IServiceCollection services, IConfiguration config)
    {
        var authority = config["Auth:Authority"]?.Trim().TrimEnd('/');
        var audience = config["Auth:Audience"]?.Trim();
        var configured = Uri.TryCreate(authority, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrWhiteSpace(audience);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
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
                RoleClaimType = "user_role",
            };
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    // Missing provider configuration never enables protected access.
                    if (!configured) context.Fail("Authentication provider is not configured.");
                    return Task.CompletedTask;
                },
            };
        });

        services.AddSingleton<IAuthorizationHandler, ProfileOwnerHandler>();
        services.AddAuthorizationBuilder()
            // New endpoints are protected unless they explicitly opt out with AllowAnonymous.
            .SetFallbackPolicy(new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .RequireAssertion(context => TryGetUserId(context.User, out _))
                .Build())
            .AddPolicy(ProfileOwnerPolicy, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new ProfileOwnerRequirement()));
        return services;
    }

    /// <summary>Reads the caller's user ID: exactly one <c>sub</c> claim holding a non-empty GUID.</summary>
    public static bool TryGetUserId(ClaimsPrincipal user, out Guid userId)
    {
        userId = Guid.Empty;
        if (user.Identity?.IsAuthenticated != true) return false;
        var subjects = user.FindAll("sub").ToArray();
        return subjects.Length == 1 && Guid.TryParse(subjects[0].Value, out userId) && userId != Guid.Empty;
    }
}

/// <summary>The caller must own the profile named in the route.</summary>
public sealed class ProfileOwnerRequirement : IAuthorizationRequirement;

/// <summary>
/// Succeeds only when the token's <c>sub</c> equals the route <c>{userId}</c>. The route ID is compared to the
/// validated token and never trusted on its own; no body, query, or header identity is read.
/// </summary>
public sealed class ProfileOwnerHandler : AuthorizationHandler<ProfileOwnerRequirement>
{
    /// <inheritdoc />
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ProfileOwnerRequirement requirement)
    {
        if (context.Resource is HttpContext http
            && ProfileSecurity.TryGetUserId(context.User, out var caller)
            && http.Request.RouteValues.TryGetValue("userId", out var raw)
            && Guid.TryParse(raw?.ToString(), out var routeUserId)
            && routeUserId == caller)
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}
