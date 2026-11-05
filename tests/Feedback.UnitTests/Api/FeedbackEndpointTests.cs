using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Feedback.Data.Repositories;
using Feedback.Domain.Services;
using Xunit;

namespace Feedback.UnitTests.Api;

// ── Basic auth tests (no JWT infrastructure needed) ───────────────────────────
public sealed class FeedbackEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public FeedbackEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var d = services.SingleOrDefault(s => s.ServiceType == typeof(IFeedbackRepository));
                if (d != null) services.Remove(d);
                services.AddSingleton<IFeedbackRepository, InMemoryFeedbackRepository>();
            });
        }).CreateClient();
    }

    [Fact]
    public async Task SubmitFeedback_NoToken_Returns401()
    {
        var res = await _client.PostAsJsonAsync("/feedback", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task GetFeedback_NoToken_Returns401()
    {
        var res = await _client.GetAsync($"/feedback/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    // ── Public endpoint ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetSummary_NoToken_Returns200()
    {
        var res = await _client.GetAsync($"/events/{Guid.NewGuid()}/feedback-summary");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task GetSummary_InvalidEventId_Returns400()
    {
        var res = await _client.GetAsync("/events/not-a-guid/feedback-summary");
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task GetSummary_UnknownEvent_ReturnsEmptySummary()
    {
        var res = await _client.GetAsync($"/events/{Guid.NewGuid()}/feedback-summary");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<dynamic>();
        Assert.NotNull(body);
    }
}

// ── Token-validation tests (use self-signed test JWT) ─────────────────────────
public sealed class FeedbackAuthTests : IClassFixture<AuthenticatedWebApplicationFactory>
{
    private readonly HttpClient _client;

    public FeedbackAuthTests(AuthenticatedWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private void SetBearer(string token) =>
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

    // ── Requirement 2: invalid / wrong-issuer token is rejected ───────────────

    [Fact]
    public async Task SubmitFeedback_GarbageToken_Returns401()
    {
        SetBearer("this.is.not.a.jwt");
        var res = await _client.PostAsJsonAsync("/feedback", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task SubmitFeedback_WrongIssuerToken_Returns401()
    {
        SetBearer(TestJwtFactory.CreateUntrustedToken());
        var res = await _client.PostAsJsonAsync("/feedback", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    // ── Requirement 3: valid token but missing required claim → 403 ───────────

    [Fact]
    public async Task SubmitFeedback_ValidToken_NoRoleClaim_Returns403()
    {
        // Token is valid but has no user_role claim — StudentSubmit policy blocks it.
        SetBearer(TestJwtFactory.CreateToken(new Claim("sub", "user-1")));
        var res = await _client.PostAsJsonAsync("/feedback", new { });
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task GetFeedback_ValidToken_NoRoleClaim_Returns403()
    {
        SetBearer(TestJwtFactory.CreateToken(new Claim("sub", "user-1")));
        var res = await _client.GetAsync($"/feedback/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    // ── Requirement 4: valid token with correct claim succeeds ────────────────

    [Fact]
    public async Task GetFeedback_ValidToken_AuthenticatedRole_Returns404NotForbidden()
    {
        // 404 means auth passed — the feedback ID just doesn't exist.
        SetBearer(TestJwtFactory.CreateToken(
            new Claim("sub", "user-1"),
            new Claim("user_role", "student")));
        var res = await _client.GetAsync($"/feedback/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task SubmitFeedback_ValidToken_StudentRole_PassesAuth_Returns400OnBadBody()
    {
        // 400 (not 401/403) means the request got past auth and hit validation.
        SetBearer(TestJwtFactory.CreateToken(
            new Claim("sub", "user-1"),
            new Claim("user_role", "student")));
        var res = await _client.PostAsJsonAsync("/feedback", new { });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    // ── Requirement 5: public endpoint still works with or without token ──────

    [Fact]
    public async Task GetSummary_ValidToken_Returns200()
    {
        SetBearer(TestJwtFactory.CreateToken(new Claim("sub", "user-1")));
        var res = await _client.GetAsync($"/events/{Guid.NewGuid()}/feedback-summary");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }
}
