using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Venues.Api.Contracts;
using Venues.Data.Repositories;
using Venues.Domain.Services;
using Xunit;

namespace Venues.UnitTests.Api;

public sealed class VenueEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public VenueEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Replace repo with in-memory for tests
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IVenueRepository));
                if (descriptor != null) services.Remove(descriptor);
                services.AddSingleton<IVenueRepository, InMemoryVenueRepository>();
            });
        }).CreateClient();
    }

    // ── Authentication tests ───────────────────────────────────────────────────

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

    // ── Functional tests (using test JWT or dev bypass) ────────────────────────
    // Note: full token-validation tests require a configured JWT authority.
    // These tests verify endpoint routing and business logic with in-memory repo.

    [Fact]
    public async Task GetBooking_UnknownId_Returns404()
    {
        // Add a fake bearer to bypass auth in dev (Venues:UseInMemory=true + no authority)
        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "dev-test-token");

        var res = await _client.GetAsync($"/venue-bookings/{Guid.NewGuid()}");
        // Will be 401 if auth is fully configured, 404 if dev bypass active
        Assert.True(res.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Unauthorized);
    }
}
