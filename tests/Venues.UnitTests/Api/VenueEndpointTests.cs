using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Venues.Data.Repositories;
using Venues.Domain.Services;
using Xunit;

namespace Venues.UnitTests.Api;

// ── Unauthenticated tests (no JWT infrastructure needed) ──────────────────────
public sealed class VenueEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public VenueEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IVenueRepository));
                if (descriptor != null) services.Remove(descriptor);
                services.AddSingleton<IVenueRepository, InMemoryVenueRepository>();
            });
        }).CreateClient();
    }

    [Fact]
    public async Task GetRooms_NoToken_Returns401()
    {
        var res = await _client.GetAsync("/rooms");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task CreateBooking_NoToken_Returns401()
    {
        var res = await _client.PostAsJsonAsync("/venue-bookings", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task CancelBooking_NoToken_Returns401()
    {
        var res = await _client.PostAsync($"/venue-bookings/{Guid.NewGuid()}/cancel", null);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }
}

// ── Token-validation tests (use self-signed test JWT) ─────────────────────────
public sealed class VenueAuthTests : IClassFixture<AuthenticatedWebApplicationFactory>
{
    private readonly HttpClient _client;

    public VenueAuthTests(AuthenticatedWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private void SetBearer(string token) =>
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

    // ── Invalid tokens are rejected ───────────────────────────────────────────

    [Fact]
    public async Task GetRooms_GarbageToken_Returns401()
    {
        SetBearer("this.is.not.a.jwt");
        var res = await _client.GetAsync("/rooms");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task GetRooms_WrongIssuerToken_Returns401()
    {
        SetBearer(TestJwtFactory.CreateUntrustedToken());
        var res = await _client.GetAsync("/rooms");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    // ── AuthenticatedRead policy: valid token with a member role (finding F4) ─

    [Fact]
    public async Task GetRooms_ValidToken_NoRoleClaim_Returns403()
    {
        // AuthenticatedRead requires student, organizer or staff, like every other service's read policy.
        SetBearer(TestJwtFactory.CreateToken(new Claim("sub", "user-1")));
        var res = await _client.GetAsync("/rooms");
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task GetRooms_ValidToken_StudentRole_Returns200()
    {
        SetBearer(TestJwtFactory.CreateToken(new Claim("sub", "user-1"), new Claim("user_role", "student")));
        var res = await _client.GetAsync("/rooms");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task GetBooking_ValidToken_NoRoleClaim_Returns403()
    {
        SetBearer(TestJwtFactory.CreateToken(new Claim("sub", "user-1")));
        var res = await _client.GetAsync($"/venue-bookings/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task GetBooking_ValidToken_StudentRole_Returns404NotForbidden()
    {
        // 404 means auth passed — the booking ID just doesn't exist.
        SetBearer(TestJwtFactory.CreateToken(new Claim("sub", "user-1"), new Claim("user_role", "student")));
        var res = await _client.GetAsync($"/venue-bookings/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    // ── OrganizerWrite policy: requires user_role = organizer or staff ────────

    [Fact]
    public async Task CreateBooking_ValidToken_NoRoleClaim_Returns403()
    {
        // POST /venue-bookings needs OrganizerWrite — no role claim → 403.
        SetBearer(TestJwtFactory.CreateToken(new Claim("sub", "user-1")));
        var res = await _client.PostAsJsonAsync("/venue-bookings", new { });
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task CancelBooking_ValidToken_NoRoleClaim_Returns403()
    {
        SetBearer(TestJwtFactory.CreateToken(new Claim("sub", "user-1")));
        var res = await _client.PostAsync($"/venue-bookings/{Guid.NewGuid()}/cancel", null);
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task CreateBooking_ValidToken_OrganizerRole_PassesAuth_Returns400OnBadBody()
    {
        // 400 (not 401/403) means auth passed; empty body fails validation.
        SetBearer(TestJwtFactory.CreateToken(
            new Claim("sub", "user-1"),
            new Claim("user_role", "organizer")));
        var res = await _client.PostAsJsonAsync("/venue-bookings", new { });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task CancelBooking_ValidToken_StaffRole_PassesAuth_Returns404()
    {
        // 404 means auth passed — the booking ID just doesn't exist.
        SetBearer(TestJwtFactory.CreateToken(
            new Claim("sub", "user-1"),
            new Claim("user_role", "staff")));
        var res = await _client.PostAsync($"/venue-bookings/{Guid.NewGuid()}/cancel", null);
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }
}
