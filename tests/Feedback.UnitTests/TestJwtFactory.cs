using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Feedback.UnitTests;

/// <summary>
/// Creates self-signed JWTs for testing. Generates a one-time RSA key pair so
/// tests never depend on a live identity provider. The same key is used to
/// configure the API's JwtBearerOptions in AuthenticatedWebApplicationFactory.
/// </summary>
public static class TestJwtFactory
{
    public const string Issuer   = "test-issuer";
    public const string Audience = "authenticated";

    // One RSA key shared for the lifetime of the test process.
    private static readonly RsaSecurityKey _signingKey = CreateKey();

    private static RsaSecurityKey CreateKey()
    {
        var rsa = RSA.Create(2048);
        return new RsaSecurityKey(rsa) { KeyId = "test-key-1" };
    }

    /// <summary>The public key to register in JwtBearerOptions.TokenValidationParameters.</summary>
    public static RsaSecurityKey PublicKey => _signingKey;

    /// <summary>Mints a valid, signed JWT with the given extra claims.</summary>
    public static string CreateToken(params Claim[] extraClaims)
    {
        var handler = new JsonWebTokenHandler();
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer             = Issuer,
            Audience           = Audience,
            Expires            = DateTime.UtcNow.AddHours(1),
            Subject            = new ClaimsIdentity(extraClaims),
            SigningCredentials = new SigningCredentials(_signingKey, SecurityAlgorithms.RsaSha256),
        };
        return handler.CreateToken(descriptor);
    }

    /// <summary>A structurally valid JWT signed by an UNTRUSTED key (simulates wrong-issuer / tampered token).</summary>
    public static string CreateUntrustedToken()
    {
        var untrustedKey = new RsaSecurityKey(RSA.Create(2048));
        var handler      = new JsonWebTokenHandler();
        var descriptor   = new SecurityTokenDescriptor
        {
            Issuer             = "evil-issuer",
            Audience           = Audience,
            Expires            = DateTime.UtcNow.AddHours(1),
            Subject            = new ClaimsIdentity(),
            SigningCredentials = new SigningCredentials(untrustedKey, SecurityAlgorithms.RsaSha256),
        };
        return handler.CreateToken(descriptor);
    }

    /// <summary>A trusted-key token whose lifetime ended an hour ago.</summary>
    public static string CreateExpiredToken(params Claim[] extraClaims) =>
        Create(Issuer, Audience, DateTime.UtcNow.AddHours(-2), DateTime.UtcNow.AddHours(-1), extraClaims);

    /// <summary>A trusted-key token from a different issuer.</summary>
    public static string CreateWrongIssuerToken(params Claim[] extraClaims) =>
        Create("https://evil.invalid/auth/v1", Audience, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(1), extraClaims);

    /// <summary>A trusted-key token for a different audience.</summary>
    public static string CreateWrongAudienceToken(params Claim[] extraClaims) =>
        Create(Issuer, "some-other-api", DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(1), extraClaims);

    /// <summary>A valid token with its signature removed and alg set to none.</summary>
    public static string CreateUnsignedToken(params Claim[] extraClaims)
    {
        var parts = CreateToken(extraClaims).Split('.');
        return Base64UrlEncoder.Encode("{\"alg\":\"none\",\"typ\":\"JWT\"}") + "." + parts[1] + ".";
    }

    private static string Create(string issuer, string audience, DateTime notBefore, DateTime expires, Claim[] claims) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer             = issuer,
            Audience           = audience,
            IssuedAt           = notBefore,
            NotBefore          = notBefore,
            Expires            = expires,
            Subject            = new ClaimsIdentity(claims),
            SigningCredentials = new SigningCredentials(_signingKey, SecurityAlgorithms.RsaSha256),
        });
}
