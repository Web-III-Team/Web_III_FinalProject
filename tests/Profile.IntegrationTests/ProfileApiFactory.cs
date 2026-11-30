using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Profile.Data.Repositories;
using Profile.Data.Storage;
using Profile.Tests.Support;

namespace Profile.IntegrationTests;

/// <summary>
/// Runs the real Profile API in memory: in-memory repository and image store (both able to fail on demand),
/// and JWT validation that trusts only <see cref="TestJwtFactory"/>'s key, issuer, and audience.
/// </summary>
public sealed class ProfileApiFactory : WebApplicationFactory<Program>
{
    /// <summary>The image store the API uses.</summary>
    public InMemoryProfileImageStore Store => Services.GetRequiredService<InMemoryProfileImageStore>();

    /// <summary>The repository the API uses.</summary>
    public ToggleableProfileRepository Repository => Services.GetRequiredService<ToggleableProfileRepository>();

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Profile:UseInMemory", "true");
        builder.UseSetting("Auth:Authority", TestJwtFactory.Issuer);
        builder.UseSetting("Auth:Audience", TestJwtFactory.Audience);

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(new ToggleableProfileRepository(new InMemoryProfileRepository()));
            services.AddSingleton<IProfileRepository>(sp => sp.GetRequiredService<ToggleableProfileRepository>());

            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.Authority = null;            // no OIDC discovery
                options.RequireHttpsMetadata = false;
                options.ConfigurationManager = null;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    RequireSignedTokens = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = TestJwtFactory.PublicKey,
                    ValidateIssuer = true,
                    ValidIssuer = TestJwtFactory.Issuer,
                    ValidateAudience = true,
                    ValidAudience = TestJwtFactory.Audience,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "sub",
                    RoleClaimType = "user_role",
                };
            });
        });
    }

    /// <summary>A client acting as one device: its own HTTP client and its own token.</summary>
    public HttpClient CreateDevice(string? token)
    {
        var client = CreateClient();
        if (token is not null) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>Resets failure switches between tests.</summary>
    public void ResetFailures()
    {
        Store.FailUploads = Store.FailReads = Store.FailDeletes = false;
        Repository.FailReads = Repository.FailSaves = false;
    }
}

/// <summary>Request helpers.</summary>
public static class ProfileRequests
{
    /// <summary>A multipart body with one part named <c>file</c>.</summary>
    public static MultipartFormDataContent Picture(byte[] content, string? contentType, string partName = "file", string fileName = "picture.png")
    {
        var part = new ByteArrayContent(content);
        if (contentType is not null) part.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        return new MultipartFormDataContent { { part, partName, fileName } };
    }
}
