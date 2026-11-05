using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace Events.IntegrationTests;

// Keys exist only in this fixture process and are never accepted by production configuration.
public sealed class TestTokens : IDisposable
{
    public const string Issuer = "https://identity.example.test";
    public const string Audience = "club-events-test";
    public const string Subject = "11111111-1111-4111-8111-111111111111";
    private readonly RSA trusted = RSA.Create(2048);
    private readonly RSA untrusted = RSA.Create(2048);
    public SecurityKey Key { get; }

    public TestTokens() => Key = new RsaSecurityKey(trusted) { KeyId = "test-trusted" };

    public string Create(string? role = "staff", string? subject = Subject,
        string issuer = Issuer, string audience = Audience, bool expired = false,
        bool wrongKey = false, bool unsigned = false, bool expires = true,
        bool forgedMetadata = false)
    {
        var claims = new List<Claim>();
        if (subject is not null) claims.Add(new Claim("sub", subject));
        if (role is not null) claims.Add(new Claim("user_role", role));
        if (forgedMetadata)
            claims.Add(new Claim("user_metadata", "{\"user_role\":\"staff\"}", JsonClaimValueTypes.Json));
        var signingKey = wrongKey ? new RsaSecurityKey(untrusted) { KeyId = "test-untrusted" } : Key;
        var credentials = unsigned ? null : new SigningCredentials(signingKey, SecurityAlgorithms.RsaSha256);
        var token = new JwtSecurityToken(issuer, audience, claims,
            notBefore: DateTime.UtcNow.AddHours(-2),
            expires: expires ? DateTime.UtcNow.AddMinutes(expired ? -10 : 10) : null,
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public void Dispose()
    {
        trusted.Dispose();
        untrusted.Dispose();
    }
}
