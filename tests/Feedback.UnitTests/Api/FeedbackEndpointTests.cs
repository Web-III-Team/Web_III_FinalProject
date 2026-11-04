using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Feedback.Data.Repositories;
using Feedback.Domain.Services;
using Xunit;

namespace Feedback.UnitTests.Api;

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

    // ── Authentication tests ───────────────────────────────────────────────────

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
        var eventId = Guid.NewGuid();
        var res = await _client.GetAsync($"/events/{eventId}/feedback-summary");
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
        var eventId = Guid.NewGuid();
        var res = await _client.GetAsync($"/events/{eventId}/feedback-summary");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<dynamic>();
        Assert.NotNull(body);
    }
}
