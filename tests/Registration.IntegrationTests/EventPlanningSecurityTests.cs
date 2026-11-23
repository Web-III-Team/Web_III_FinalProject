extern alias EventsProvider;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Registration.Api.Contracts;
using EventResponse = EventsProvider::Events.Api.Contracts.EventResponse;

namespace Registration.IntegrationTests;

public sealed class EventPlanningSecurityTests(SecurityHost tokens) : IClassFixture<SecurityHost>
{
    [Theory]
    [InlineData("success", 201)]
    [InlineData("not-found", 400)]
    [InlineData("unauthorized", 403)]
    [InlineData("forbidden", 403)]
    [InlineData("offline", 503)]
    [InlineData("timeout", 503)]
    [InlineData("server-error", 503)]
    [InlineData("malformed", 503)]
    [InlineData("wrong-id", 503)]
    [InlineData("missing-status", 503)]
    public async Task LookupForwardsCallerTokenAndFailuresNeverWrite(string scenario, int expected)
    {
        var eventId = Guid.NewGuid();
        var token = tokens.Token(role: "organizer");
        var now = DateTimeOffset.UtcNow;
        var setup = new ConfigureRegistrationRequest(eventId, 3, now.AddHours(-1), now.AddHours(1));
        var published = new EventResponse(eventId, Guid.NewGuid(), Guid.Parse(SecurityHost.Subject), "Workshop",
            null, now.AddHours(2), now.AddHours(3), "published", 2);
        var calls = 0;

        using var host = Host(async (request, cancellationToken) =>
        {
            calls++;
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal($"http://localhost:5102/events/{eventId}", request.RequestUri?.AbsoluteUri);
            Assert.Null(request.Content);
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal(token, request.Headers.Authorization?.Parameter);

            if (scenario == "timeout")
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);

            return scenario switch
            {
                "success" or "timeout" => new(HttpStatusCode.OK) { Content = JsonContent.Create(published) },
                "not-found" => new(HttpStatusCode.NotFound),
                "unauthorized" => new(HttpStatusCode.Unauthorized),
                "forbidden" => new(HttpStatusCode.Forbidden),
                "offline" => throw new HttpRequestException("sensitive-upstream-detail"),
                "server-error" => new(HttpStatusCode.InternalServerError),
                "malformed" => new(HttpStatusCode.OK) { Content = new StringContent("not-json") },
                "wrong-id" => new(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(published with { Id = Guid.NewGuid() })
                },
                "missing-status" => new(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = eventId }) },
                _ => throw new ArgumentOutOfRangeException(nameof(scenario))
            };
        }, scenario == "timeout" ? TimeSpan.FromMilliseconds(100) : null);
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        using var response = await client.PostAsJsonAsync("/registration-events", setup);
        using var saved = await client.GetAsync($"/registration-events/{eventId}");

        Assert.Equal(expected, (int)response.StatusCode);
        Assert.Equal(1, calls);
        if (expected == 201)
        {
            var settings = new RegistrationSettingsResponse(eventId, setup.Capacity, setup.OpensAt, setup.ClosesAt, setup.Capacity);
            Assert.Equal($"/registration-events/{eventId}", response.Headers.Location?.OriginalString);
            Assert.Equal(settings, await response.Content.ReadFromJsonAsync<RegistrationSettingsResponse>());
            Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
            Assert.Equal(settings, await saved.Content.ReadFromJsonAsync<RegistrationSettingsResponse>());
        }
        else
        {
            var (title, code) = expected switch
            {
                400 => ("Event does not exist.", "event_not_found"),
                403 => ("Event Planning access denied.", "event_access_denied"),
                _ => ("Event Planning is unavailable.", "dependency_unavailable")
            };
            Assert.Equal($"{{\"status\":{expected},\"title\":\"{title}\",\"code\":\"{code}\"}}", await response.Content.ReadAsStringAsync());
            Assert.Equal(HttpStatusCode.NotFound, saved.StatusCode);
        }
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("malformed")]
    [InlineData("expired")]
    [InlineData("wrong-issuer")]
    [InlineData("wrong-audience")]
    [InlineData("bad-signature")]
    public async Task InvalidCallerCannotReachDependency(string scenario)
    {
        using var host = Host((_, _) => throw new InvalidOperationException("Dependency must not be called"));
        using var client = host.CreateClient();
        if (scenario != "missing")
            client.DefaultRequestHeaders.Authorization = new("Bearer", scenario == "malformed" ? "not.a.jwt" : tokens.Token(scenario, role: "organizer"));
        var eventId = Guid.NewGuid();
        (HttpMethod Method, string Route)[] routes =
        [
            (HttpMethod.Post, $"/registration-events"),
            (HttpMethod.Get, $"/registration-events/{eventId}"),
            (HttpMethod.Post, $"/registrations"),
            (HttpMethod.Get, $"/registrations/{eventId}"),
            (HttpMethod.Post, $"/registrations/{eventId}/cancel")
        ];
        foreach (var route in routes)
        {
            using var request = new HttpRequestMessage(route.Method, route.Route) { Content = JsonContent.Create(new { eventId }) };
            using var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Contains(response.Headers.WwwAuthenticate, h => h.Scheme == "Bearer");
        }
    }

    private WebApplicationFactory<Program> Host(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> response,
        TimeSpan? timeout = null) =>
        tokens.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            { ["Registration:UseInMemory"] = "true", ["EventPlanning:BaseUrl"] = "http://localhost:5102" }));
            builder.ConfigureTestServices(services =>
            {
                var eventPlanning = services.AddHttpClient("EventPlanning")
                    .ConfigurePrimaryHttpMessageHandler(() => new Handler(response));
                if (timeout is { } duration)
                    eventPlanning.ConfigureHttpClient(client => client.Timeout = duration);
            });
        });

    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            response(request, ct);
    }
}
