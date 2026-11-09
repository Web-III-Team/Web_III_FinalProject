using Feedback.Data.Repositories;
using Feedback.Domain.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Feedback.UnitTests;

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
                d => d.ServiceType == typeof(IFeedbackRepository));
            if (repoDescriptor != null) services.Remove(repoDescriptor);
            services.AddSingleton<IFeedbackRepository, InMemoryFeedbackRepository>();

            // Override JWT validation to use our self-signed test key
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.Authority             = null; // disable OIDC discovery
                options.RequireHttpsMetadata  = false;
                options.Events                = new JwtBearerEvents(); // remove any fail-fast from unconfigured state
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer           = true,
                    ValidIssuer              = TestJwtFactory.Issuer,
                    ValidateAudience         = true,
                    ValidAudience            = TestJwtFactory.Audience,
                    ValidateLifetime         = true,
                    ValidateIssuerSigningKey = true,
                    RequireSignedTokens      = true,
                    IssuerSigningKey         = TestJwtFactory.PublicKey,
                    NameClaimType            = "sub",
                    RoleClaimType            = "user_role",
                };
            });
        });
    }
}
