using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Venues.Data.Repositories;
using Venues.Domain.Services;

namespace Venues.UnitTests;

/// <summary>
/// WebApplicationFactory that:
/// 1. Swaps in the in-memory repository so no database is needed.
/// 2. Overrides JwtBearerOptions to trust only the test RSA key —
///    no live identity provider required.
/// </summary>
public sealed class AuthenticatedWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Replace repository with in-memory implementation
            var repoDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(IVenueRepository));
            if (repoDescriptor != null) services.Remove(repoDescriptor);
            services.AddSingleton<IVenueRepository, InMemoryVenueRepository>();

            // Override JWT validation to use our self-signed test key
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.Authority             = null;  // disable OIDC discovery
                options.RequireHttpsMetadata  = false; // test host uses HTTP
                options.Events                = new JwtBearerEvents();  // clear any fail-fast handler set when Authority is blank
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer           = true,
                    ValidIssuer              = TestJwtFactory.Issuer,
                    ValidateAudience         = true,
                    ValidAudience            = TestJwtFactory.Audience,
                    ValidateLifetime         = true,
                    ValidateIssuerSigningKey = true,
                    RequireSignedTokens      = true,
                    RequireExpirationTime    = true,
                    IssuerSigningKey         = TestJwtFactory.PublicKey,
                    NameClaimType            = "sub",
                    RoleClaimType            = "user_role",
                };
            });
        });
    }
}
