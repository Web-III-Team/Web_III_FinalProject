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
}
