using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Registration.IntegrationTests;

public sealed class EventPlanningSecurityTests(SecurityHost tokens) : IClassFixture<SecurityHost>
{
    [Theory]
    [InlineData("success", 201)]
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
        var calls = 0;
        using var host = Host(request =>
        {
            calls++;
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal(token, request.Headers.Authorization?.Parameter);
            Assert.Equal($"/events/{eventId}", request.RequestUri!.AbsolutePath);
            return scenario switch
            {
                "unauthorized" => new(HttpStatusCode.Unauthorized),
                "forbidden" => new(HttpStatusCode.Forbidden),
                "offline" => throw new HttpRequestException("sensitive-upstream-detail"),
                "timeout" => throw new TaskCanceledException("sensitive-upstream-detail"),
                "server-error" => new(HttpStatusCode.InternalServerError),
                "malformed" => new(HttpStatusCode.OK) { Content = new StringContent("not-json") },
                "wrong-id" => new(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = Guid.NewGuid(), status = "published" }) },
                "missing-status" => new(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = eventId }) },
                _ => new(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = eventId, status = "published" }) }
            };
        });
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        using var response = await client.PostAsJsonAsync("/registration-events", new { eventId, capacity = 3, opensAt = DateTimeOffset.UtcNow.AddHours(-1), closesAt = DateTimeOffset.UtcNow.AddHours(1) });
        Assert.Equal(expected, (int)response.StatusCode);
        Assert.Equal(1, calls);
        if (expected == 201)
        {
            using var saved = await client.GetAsync($"/registration-events/{eventId}");
            Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        }
        else
        {
            var code = expected == 403 ? "event_access_denied" : "dependency_unavailable";
            var title = expected == 403 ? "Event Planning access denied." : "Event Planning is unavailable.";
            Assert.Equal($"{{\"status\":{expected},\"title\":\"{title}\",\"code\":\"{code}\"}}", await response.Content.ReadAsStringAsync());
            using var saved = await client.GetAsync($"/registration-events/{eventId}");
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
        using var host = Host(_ => throw new InvalidOperationException("Dependency must not be called"));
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

    private WebApplicationFactory<Program> Host(Func<HttpRequestMessage, HttpResponseMessage> response) =>
        tokens.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            { ["Registration:UseInMemory"] = "true", ["EventPlanning:BaseUrl"] = "http://localhost:5102" }));
            builder.ConfigureTestServices(services => services.AddHttpClient("EventPlanning")
                .ConfigurePrimaryHttpMessageHandler(() => new Handler(response)));
        });
    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => Task.FromResult(response(request));
    }
}
