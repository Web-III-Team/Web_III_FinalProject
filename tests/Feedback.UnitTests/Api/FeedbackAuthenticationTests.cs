using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Xunit;

namespace Feedback.UnitTests.Api;

/// <summary>
/// M4-09.2 (#76): every protected Feedback route rejects missing, malformed, expired, wrong-issuer,
/// wrong-audience, untrusted-key and unsigned tokens with 401, and accepts a valid one. The summary route stays
/// public under the new fallback policy. Also covers CORS (findings F5, F8).
/// </summary>
public sealed class FeedbackAuthenticationTests(AuthenticatedWebApplicationFactory factory)
    : IClassFixture<AuthenticatedWebApplicationFactory>
{
    private static readonly Claim Sub = new("sub", Guid.NewGuid().ToString());
    private static readonly Claim Student = new("user_role", "student");

    public static TheoryData<string, string> ProtectedRoutes => new()
    {
        { "POST", "/feedback" },
        { "GET", $"/feedback/{Guid.NewGuid()}" },
    };

    private async Task<HttpStatusCode> SendAsync(string method, string route, string? token)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), route);
        if (method == "POST") request.Content = JsonContent.Create(new { });
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (await factory.CreateClient().SendAsync(request)).StatusCode;
    }

    [Theory, MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_NoToken_Returns401(string method, string route) =>
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(method, route, null));

    [Theory, MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_MalformedToken_Returns401(string method, string route) =>
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(method, route, "this.is.not.a.jwt"));

    [Theory, MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_ExpiredToken_Returns401(string method, string route) =>
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(method, route, TestJwtFactory.CreateExpiredToken(Sub, Student)));

    [Theory, MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_WrongIssuerToken_Returns401(string method, string route) =>
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(method, route, TestJwtFactory.CreateWrongIssuerToken(Sub, Student)));

    [Theory, MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_WrongAudienceToken_Returns401(string method, string route) =>
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(method, route, TestJwtFactory.CreateWrongAudienceToken(Sub, Student)));

    [Theory, MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_UntrustedSigningKey_Returns401(string method, string route) =>
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(method, route, TestJwtFactory.CreateUntrustedToken()));

    [Theory, MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_UnsignedToken_Returns401(string method, string route) =>
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(method, route, TestJwtFactory.CreateUnsignedToken(Sub, Student)));

    [Theory, MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_ValidToken_PassesAuthentication(string method, string route)
    {
        var status = await SendAsync(method, route, TestJwtFactory.CreateToken(Sub, Student));
        Assert.NotEqual(HttpStatusCode.Unauthorized, status);
        Assert.NotEqual(HttpStatusCode.Forbidden, status);
    }

    [Fact]
    public async Task Summary_NoToken_StaysPublicUnderFallbackPolicy() =>
        Assert.Equal(HttpStatusCode.OK, await SendAsync("GET", $"/events/{Guid.NewGuid()}/feedback-summary", null));

    [Fact]
    public async Task UnknownRoute_NoToken_Returns401FromFallbackPolicy() =>
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync("GET", "/not-a-route", null));

    [Fact]
    public async Task Swagger_NoToken_Returns200InDevelopment() =>
        Assert.Equal(HttpStatusCode.OK, await SendAsync("GET", "/swagger/v1/swagger.json", null));

    [Fact]
    public async Task CorsPreflight_ConfiguredClientOrigin_IsAllowed()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/feedback");
        request.Headers.Add("Origin", "http://localhost:5174");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal("http://localhost:5174", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task CorsPreflight_UnknownOrigin_GetsNoAllowOriginHeader()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/feedback");
        request.Headers.Add("Origin", "https://evil.example");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        var response = await factory.CreateClient().SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
