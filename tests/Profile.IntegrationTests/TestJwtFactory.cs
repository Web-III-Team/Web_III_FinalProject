using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Profile.IntegrationTests;

/// <summary>
/// Mints JWTs signed by a process-local RSA key, so tests never depend on a live identity provider.
/// <see cref="ProfileApiFactory"/> configures the API to trust only this key, issuer, and audience.
/// </summary>
public static class TestJwtFactory
{
    public const string Issuer = "https://test-issuer.invalid/auth/v1";
    public const string Audience = "authenticated";

    private static readonly RsaSecurityKey SigningKey = new(RSA.Create(2048)) { KeyId = "profile-test-key" };

    /// <summary>The key the API trusts in tests.</summary>
    public static RsaSecurityKey PublicKey => SigningKey;

    /// <summary>A valid token for the user. Each call yields a distinct token (new <c>jti</c>), like separate sign-ins.</summary>
    public static string CreateToken(Guid userId, params Claim[] extraClaims) =>
        Create(userId, Issuer, Audience, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(1), SigningKey, extraClaims);

    /// <summary>A token that expired an hour ago.</summary>
    public static string CreateExpiredToken(Guid userId) =>
        Create(userId, Issuer, Audience, DateTime.UtcNow.AddHours(-2), DateTime.UtcNow.AddHours(-1), SigningKey);

    /// <summary>A correctly signed token from a different issuer.</summary>
    public static string CreateWrongIssuerToken(Guid userId) =>
        Create(userId, "https://evil.invalid/auth/v1", Audience, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(1), SigningKey);

    /// <summary>A correctly signed token for a different audience.</summary>
    public static string CreateWrongAudienceToken(Guid userId) =>
        Create(userId, Issuer, "some-other-api", DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(1), SigningKey);

    /// <summary>A well-formed token signed by an untrusted key.</summary>
    public static string CreateUntrustedToken(Guid userId) =>
        Create(userId, Issuer, Audience, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(1), new RsaSecurityKey(RSA.Create(2048)));

    /// <summary>A valid token with no <c>sub</c> claim.</summary>
    public static string CreateTokenWithoutSubject() =>
        Create(null, Issuer, Audience, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(1), SigningKey);

    /// <summary>A token with signature, issuer, and audience valid but the signature algorithm stripped (<c>alg: none</c>).</summary>
    public static string CreateUnsignedToken(Guid userId)
    {
        var signed = CreateToken(userId);
        var parts = signed.Split('.');
        var header = Base64UrlEncoder.Encode("""{"alg":"none","typ":"JWT"}""");
        return $"{header}.{parts[1]}.";
    }

    private static string Create(Guid? userId, string issuer, string audience, DateTime notBefore, DateTime expires,
        SecurityKey key, params Claim[] extraClaims)
    {
        var claims = new List<Claim>(extraClaims) { new("jti", Guid.NewGuid().ToString()) };
        if (userId is { } id) claims.Add(new Claim("sub", id.ToString()));
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            IssuedAt = notBefore,
            NotBefore = notBefore,
            Expires = expires,
            Subject = new ClaimsIdentity(claims),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256),
        });
    }
}
