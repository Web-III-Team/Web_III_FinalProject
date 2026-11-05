using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Registration.Api.Contracts;

namespace Registration.IntegrationTests;

public sealed class SecurityHost : WebApplicationFactory<Program>
{
    public const string Issuer = "https://issuer.example.test/auth/v1";
    public const string Audience = "test-api";
    public const string Subject = "11111111-1111-4111-8111-111111111111";
    private readonly RSA rsa = RSA.Create(2048);
    private readonly RSA otherRsa = RSA.Create(2048);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
            new Dictionary<string, string?> { ["Auth:Authority"] = Issuer, ["Auth:Audience"] = Audience }));
        builder.ConfigureServices(services =>
        {
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var metadata = new OpenIdConnectConfiguration { Issuer = Issuer };
                metadata.SigningKeys.Add(new RsaSecurityKey(rsa.ExportParameters(false)) { KeyId = "trusted-test-key" });
                // Static provider metadata only; real bearer validation and production events remain.
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(metadata);
            });
            services.AddTransient<IStartupFilter, PolicyProbeRoutes>();
        });
    }

    public string Token(string scenario = "valid", string? role = "student", string? subject = null)
    {
        var claims = new List<Claim>();
        if (scenario != "missing-sub") claims.Add(new Claim("sub", scenario == "bad-sub" ? "not-a-uuid" : subject ?? Subject));
        if (role is not null) claims.Add(new Claim("user_role", role));
        if (scenario == "metadata-only") claims.Add(new Claim("user_metadata", "{\"user_role\":\"staff\"}"));
        if (scenario == "wrong-scope") claims.Add(new Claim("scope", "unrelated.write"));
        if (scenario == "duplicate-role") claims.Add(new Claim("user_role", "staff"));
        var key = new RsaSecurityKey(scenario == "bad-signature" ? otherRsa : rsa) { KeyId = "trusted-test-key" };
        var now = DateTime.UtcNow;
        var jwt = new JwtSecurityToken(
            issuer: scenario == "wrong-issuer" ? "https://other.example.test" : Issuer,
            audience: scenario == "wrong-audience" ? "another-api" : Audience,
            claims: claims,
            notBefore: now.AddHours(-2),
            expires: scenario == "expired" ? now.AddHours(-1) : now.AddMinutes(10),
            signingCredentials: scenario == "unsigned" ? null : new SigningCredentials(key, SecurityAlgorithms.RsaSha256));
        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) { rsa.Dispose(); otherRsa.Dispose(); }
    }

    private sealed class PolicyProbeRoutes : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Map("/__tests", probe =>
            {
                probe.UseRouting();
                probe.UseAuthentication();
                probe.UseAuthorization();
                probe.UseEndpoints(endpoints =>
                {
                    foreach (var permission in new[] { "registration.read", "registration.write", "registration.manage" })
                        endpoints.MapGet("/" + permission, () => Results.Ok())
                            .RequireAuthorization(permission);
                });
            });
            next(app);
        };
    }
}

public sealed class SecurityEndpointTests(SecurityHost factory) : IClassFixture<SecurityHost>
{
    [Fact]
    public async Task Access_MissingToken_Returns401()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/access");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, header => header.Scheme == "Bearer");
    }

    [Theory]
    [InlineData("malformed")]
    [InlineData("unsigned")]
    [InlineData("bad-signature")]
    [InlineData("expired")]
    [InlineData("wrong-issuer")]
    [InlineData("wrong-audience")]
    public async Task Access_InvalidToken_Returns401(string scenario)
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            scenario == "malformed" ? "not.a.jwt" : factory.Token(scenario));
        using var response = await client.GetAsync("/access");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("valid", null)]
    [InlineData("valid", "administrator")]
    [InlineData("wrong-scope", null)]
    [InlineData("metadata-only", null)]
    [InlineData("missing-sub", "student")]
    [InlineData("bad-sub", "student")]
    [InlineData("duplicate-role", "student")]
    public async Task Access_InsufficientOrAmbiguousClaims_Returns403(string scenario, string? role)
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", factory.Token(scenario, role));
        using var response = await client.GetAsync("/access");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("student", 2)]
    [InlineData("organizer", 3)]
    [InlineData("staff", 3)]
    public async Task Access_RecognizedRole_ReturnsOnlyOwnValidatedIdentity(string role, int permissionCount)
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", factory.Token(role: role));
        client.DefaultRequestHeaders.Add("X-User-Id", "untrusted-client-identity");
        using var response = await client.GetAsync("/access");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var access = await response.Content.ReadFromJsonAsync<AccessResponse>();
        Assert.Equal(SecurityHost.Subject, access?.Subject);
        Assert.Equal(permissionCount, access?.Permissions.Length);
        Assert.All(access!.Permissions, permission => Assert.StartsWith("registration.", permission));
    }

    [Theory]
    [InlineData("registration.read", "student", 200)]
    [InlineData("registration.read", "staff", 200)]
    [InlineData("registration.write", "student", 200)]
    [InlineData("registration.write", "staff", 200)]
    [InlineData("registration.manage", "student", 403)]
    [InlineData("registration.manage", "organizer", 200)]
    [InlineData("registration.manage", "staff", 200)]
    [InlineData("registration.manage", null, 403)]
    public async Task NamedPolicy_EnforcesOperationPermission(string permission, string? role, int expectedStatus)
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", factory.Token(role: role));
        using var response = await client.GetAsync("/__tests/" + permission);
        Assert.Equal((HttpStatusCode)expectedStatus, response.StatusCode);
    }

    [Fact]
    public async Task Health_WithoutToken_RemainsPublic()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Access_UnconfiguredProvider_RejectsEvenOtherwiseValidTestToken()
    {
        using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["Auth:Authority"] = "", ["Auth:Audience"] = "" })));
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", factory.Token());
        using var response = await client.GetAsync("/access");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
