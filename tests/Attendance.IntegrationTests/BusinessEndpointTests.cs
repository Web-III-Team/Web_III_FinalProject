using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Attendance.IntegrationTests;

public sealed class BusinessEndpointTests(SecurityHost tokens) : IClassFixture<SecurityHost>
{
    [Fact]
    public async Task SessionRequiresManagerAndPublishedEventAndClosesIdempotently()
    {
        var eventId = Guid.NewGuid();
        using var host = Host("published", null);
        using var client = host.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/check-in-sessions", new { eventId })).StatusCode);
        Authorize(client, tokens.Token());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/check-in-sessions", new { eventId })).StatusCode);
        Authorize(client, tokens.Token(role: "organizer"));
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/check-in-sessions", new { eventId })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/check-in-sessions", new { eventId })).StatusCode);
        var closed = await client.PostAsync($"/check-in-sessions/{eventId}/close", null);
        Assert.Equal(HttpStatusCode.OK, closed.StatusCode);
        var first = await closed.Content.ReadAsStringAsync();
        var repeat = await client.PostAsync($"/check-in-sessions/{eventId}/close", null);
        Assert.Equal(first, await repeat.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/check-in-sessions/{eventId}")).StatusCode);
    }

    [Fact]
    public async Task UnpublishedOrUnavailableEventNeverOpensSession()
    {
        var eventId = Guid.NewGuid();
        using (var draftHost = Host("draft", null))
        using (var draftClient = draftHost.CreateClient())
        {
            Authorize(draftClient, tokens.Token(role: "staff"));
            var response = await draftClient.PostAsJsonAsync("/check-in-sessions", new { eventId });
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("event_not_published", await Code(response));
            Assert.Equal(HttpStatusCode.NotFound, (await draftClient.GetAsync($"/check-in-sessions/{eventId}")).StatusCode);
        }
        using var offlineHost = Host(null, null);
        using var offlineClient = offlineHost.CreateClient();
        Authorize(offlineClient, tokens.Token(role: "staff"));
        var outage = await offlineClient.PostAsJsonAsync("/check-in-sessions", new { eventId });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, outage.StatusCode);
        Assert.Equal("dependency_unavailable", await Code(outage));
        Assert.Equal(HttpStatusCode.NotFound, (await offlineClient.GetAsync($"/check-in-sessions/{eventId}")).StatusCode);
    }

    [Fact]
    public async Task CheckInRequiresActiveMatchingRegistrationAndEnforcesOwnership()
    {
        var eventId = Guid.NewGuid();
        var activeId = Guid.NewGuid();
        var cancelledId = Guid.NewGuid();
        using var host = Host("published", (id, request) =>
        {
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            return id == activeId ? (eventId, Guid.Parse(SecurityHost.Subject), "active")
                : id == cancelledId ? (eventId, Guid.NewGuid(), "cancelled") : null;
        });
        using var client = host.CreateClient();
        Authorize(client, tokens.Token(role: "staff"));
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/check-in-sessions", new { eventId })).StatusCode);
        Authorize(client, tokens.Token());
        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.PostAsJsonAsync($"/check-in-sessions/{eventId}/check-ins", new { registrationId = activeId })).StatusCode);
        Authorize(client, tokens.Token(role: "staff"));
        var ineligible = await client.PostAsJsonAsync($"/check-in-sessions/{eventId}/check-ins", new { registrationId = cancelledId });
        Assert.Equal(HttpStatusCode.Conflict, ineligible.StatusCode);
        Assert.Equal("registration_ineligible", await Code(ineligible));
        var created = await client.PostAsJsonAsync($"/check-in-sessions/{eventId}/check-ins", new { registrationId = activeId });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var dto = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        var id = dto.RootElement.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict,
            (await client.PostAsJsonAsync($"/check-in-sessions/{eventId}/check-ins", new { registrationId = activeId })).StatusCode);
        Authorize(client, tokens.Token(subject: Guid.NewGuid().ToString()));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/attendance/{id}")).StatusCode);
        Authorize(client, tokens.Token());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/attendance/{id}")).StatusCode);
        Authorize(client, tokens.Token(role: "staff"));
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/check-in-sessions/{eventId}/close", null)).StatusCode);
        Assert.Equal("session_closed", await Code(await client.PostAsJsonAsync(
            $"/check-in-sessions/{eventId}/check-ins", new { registrationId = activeId })));
    }

    [Fact]
    public async Task RegistrationOutageDoesNotCheckIn()
    {
        var eventId = Guid.NewGuid();
        using var host = Host("published", (_, _) => throw new HttpRequestException("offline"));
        using var client = host.CreateClient();
        Authorize(client, tokens.Token(role: "staff"));
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/check-in-sessions", new { eventId })).StatusCode);
        var response = await client.PostAsJsonAsync($"/check-in-sessions/{eventId}/check-ins", new { registrationId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("dependency_unavailable", await Code(response));
    }

    private WebApplicationFactory<Program> Host(string? eventStatus,
        Func<Guid, HttpRequestMessage, (Guid EventId, Guid StudentId, string Status)?>? registration) =>
        tokens.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Attendance:UseInMemory"] = "true", ["EventPlanning:BaseUrl"] = "http://localhost:5102",
                ["Registration:BaseUrl"] = "http://localhost:5104"
            }));
            builder.ConfigureTestServices(services =>
            {
                services.AddHttpClient("EventPlanning").ConfigurePrimaryHttpMessageHandler(() => new EventHandler(eventStatus));
                services.AddHttpClient("Registration").ConfigurePrimaryHttpMessageHandler(() => new RegistrationHandler(registration));
            });
        });
    private static void Authorize(HttpClient client, string token) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    private static async Task<string> Code(HttpResponseMessage response)
    {
        using var dto = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return dto.RootElement.GetProperty("code").GetString()!;
    }
    private sealed class EventHandler(string? status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (status is null) throw new HttpRequestException("offline");
            var id = Guid.Parse(request.RequestUri!.Segments.Last());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            { Content = JsonContent.Create(new { id, status }) });
        }
    }
    private sealed class RegistrationHandler(
        Func<Guid, HttpRequestMessage, (Guid EventId, Guid StudentId, string Status)?>? registration) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (registration is null) throw new HttpRequestException("offline");
            var id = Guid.Parse(request.RequestUri!.Segments.Last());
            var value = registration(id, request);
            return Task.FromResult(value is null ? new HttpResponseMessage(HttpStatusCode.NotFound) :
                new HttpResponseMessage(HttpStatusCode.OK)
                { Content = JsonContent.Create(new { id, eventId = value.Value.EventId,
                    studentId = value.Value.StudentId, status = value.Value.Status }) });
        }
    }
}
