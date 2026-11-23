extern alias RegistrationProvider;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Attendance.Api.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using EventRegistrationResponse = RegistrationProvider::Registration.Api.Contracts.EventRegistrationResponse;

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
        var studentId = Guid.Parse(SecurityHost.Subject);
        var staffToken = tokens.Token(role: "staff", subject: Guid.NewGuid().ToString());
        var active = ActiveRegistration(eventId, studentId);
        var cancelled = ActiveRegistration(eventId, studentId) with
        {
            Status = "cancelled",
            CancelledAt = DateTimeOffset.UtcNow
        };
        var expectedRegistration = active;
        using var host = Host("published", (request, _) =>
        {
            AssertRegistrationLookup(request, expectedRegistration.Id, staffToken);
            return Task.FromResult(RegistrationResponse(expectedRegistration));
        });
        using var client = host.CreateClient();
        Authorize(client, staffToken);
        using var opened = await client.PostAsJsonAsync("/check-in-sessions", new OpenSessionRequest(eventId));
        Assert.Equal(HttpStatusCode.Created, opened.StatusCode);

        var checkInPath = $"/check-in-sessions/{eventId}/check-ins";
        Authorize(client, tokens.Token());
        using var denied = await client.PostAsJsonAsync(checkInPath, new CheckInRequest(active.Id));
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        Authorize(client, staffToken);
        expectedRegistration = cancelled;
        using var ineligible = await client.PostAsJsonAsync(checkInPath, new CheckInRequest(cancelled.Id));
        Assert.Equal(HttpStatusCode.Conflict, ineligible.StatusCode);
        Assert.Equal("registration_ineligible", await Code(ineligible));

        expectedRegistration = active;
        using var created = await client.PostAsJsonAsync(checkInPath, new CheckInRequest(active.Id));
        var attendance = await AssertCreatedCheckIn(created, active);
        using var duplicate = await client.PostAsJsonAsync(checkInPath, new CheckInRequest(active.Id));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var attendancePath = $"/attendance/{attendance.Id}";
        Authorize(client, tokens.Token(subject: Guid.NewGuid().ToString()));
        using var unrelatedRead = await client.GetAsync(attendancePath);
        Assert.Equal(HttpStatusCode.Forbidden, unrelatedRead.StatusCode);
        Authorize(client, tokens.Token());
        Assert.Equal(attendance, await client.GetFromJsonAsync<AttendanceResponse>(attendancePath));

        Authorize(client, staffToken);
        using var close = await client.PostAsync($"/check-in-sessions/{eventId}/close", null);
        Assert.Equal(HttpStatusCode.OK, close.StatusCode);
        using var afterClose = await client.PostAsJsonAsync(checkInPath, new CheckInRequest(active.Id));
        Assert.Equal("session_closed", await Code(afterClose));
    }

    [Theory]
    [InlineData("offline", HttpStatusCode.ServiceUnavailable)]
    [InlineData("timeout", HttpStatusCode.ServiceUnavailable)]
    [InlineData("server-error", HttpStatusCode.ServiceUnavailable)]
    [InlineData("malformed", HttpStatusCode.ServiceUnavailable)]
    [InlineData("wrong-registration", HttpStatusCode.Conflict)]
    [InlineData("wrong-event", HttpStatusCode.Conflict)]
    [InlineData("missing-student", HttpStatusCode.Conflict)]
    [InlineData("not-found", HttpStatusCode.NotFound)]
    [InlineData("unauthorized", HttpStatusCode.Forbidden)]
    [InlineData("forbidden", HttpStatusCode.Forbidden)]
    public async Task RegistrationLookupFailure_ReturnsSafeErrorWithoutChangingCheckInState(
        string scenario, HttpStatusCode expectedStatus)
    {
        const string upstreamDetail = "synthetic internal Registration diagnostic";
        var eventId = Guid.NewGuid();
        var active = ActiveRegistration(eventId, Guid.NewGuid());
        var token = tokens.Token(role: "staff");
        var retry = false;
        var calls = 0;
        using var host = Host("published", async (request, cancellationToken) =>
        {
            calls++;
            AssertRegistrationLookup(request, active.Id, token);
            if (retry)
                return RegistrationResponse(active);

            if (scenario == "timeout")
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);

            return scenario switch
            {
                "timeout" => RegistrationResponse(active),
                "offline" => throw new HttpRequestException(upstreamDetail),
                "server-error" => new(HttpStatusCode.InternalServerError) { Content = new StringContent(upstreamDetail) },
                "malformed" => new(HttpStatusCode.OK) { Content = new StringContent(upstreamDetail) },
                "wrong-registration" => RegistrationResponse(active with { Id = Guid.NewGuid() }),
                "wrong-event" => RegistrationResponse(active with { EventId = Guid.NewGuid() }),
                "missing-student" => new(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { active.Id, active.EventId, active.Status })
                },
                "not-found" => new(HttpStatusCode.NotFound),
                "unauthorized" => new(HttpStatusCode.Unauthorized),
                "forbidden" => new(HttpStatusCode.Forbidden),
                _ => throw new ArgumentOutOfRangeException(nameof(scenario))
            };
        }, scenario == "timeout" ? TimeSpan.FromMilliseconds(100) : null);
        using var client = host.CreateClient();
        Authorize(client, token);
        using var opened = await client.PostAsJsonAsync("/check-in-sessions", new OpenSessionRequest(eventId));
        Assert.Equal(HttpStatusCode.Created, opened.StatusCode);
        var session = await opened.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.NotNull(session);

        var checkInPath = $"/check-in-sessions/{eventId}/check-ins";
        var checkIn = new CheckInRequest(active.Id);
        using var rejected = await client.PostAsJsonAsync(checkInPath, checkIn);

        Assert.Equal(expectedStatus, rejected.StatusCode);
        var (title, code) = expectedStatus switch
        {
            HttpStatusCode.Conflict => ("Registration is not eligible for this event.", "registration_ineligible"),
            HttpStatusCode.NotFound => ("Registration not found.", "registration_not_found"),
            HttpStatusCode.Forbidden => ("Registration access denied.", "registration_access_denied"),
            _ => ("Registration is unavailable.", "dependency_unavailable")
        };
        Assert.Equal($"{{\"status\":{(int)expectedStatus},\"title\":\"{title}\",\"code\":\"{code}\"}}",
            await rejected.Content.ReadAsStringAsync());
        Assert.Equal(1, calls);
        Assert.Equal(session, await client.GetFromJsonAsync<SessionResponse>($"/check-in-sessions/{eventId}"));

        retry = true;
        using var retried = await client.PostAsJsonAsync(checkInPath, checkIn);
        await AssertCreatedCheckIn(retried, active);
        Assert.Equal(2, calls);
    }

    private static EventRegistrationResponse ActiveRegistration(Guid eventId, Guid studentId) =>
        new(Guid.NewGuid(), eventId, studentId, "active", DateTimeOffset.UtcNow, null);

    private static HttpResponseMessage RegistrationResponse(EventRegistrationResponse registration) =>
        new(HttpStatusCode.OK) { Content = JsonContent.Create(registration) };

    private static void AssertRegistrationLookup(HttpRequestMessage request, Guid registrationId, string token)
    {
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal($"http://localhost:5104/registrations/{registrationId}", request.RequestUri?.AbsoluteUri);
        Assert.Null(request.Content);
        Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
        Assert.Equal(token, request.Headers.Authorization?.Parameter);
    }

    private static async Task<AttendanceResponse> AssertCreatedCheckIn(
        HttpResponseMessage response, EventRegistrationResponse registration)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var attendance = await response.Content.ReadFromJsonAsync<AttendanceResponse>();
        Assert.NotNull(attendance);
        Assert.NotEqual(Guid.Empty, attendance.Id);
        Assert.Equal(registration.Id, attendance.RegistrationId);
        Assert.Equal(registration.EventId, attendance.EventId);
        Assert.Equal(registration.StudentId, attendance.StudentId);
        Assert.Equal($"/attendance/{attendance.Id}", response.Headers.Location?.OriginalString);
        return attendance;
    }

    private WebApplicationFactory<Program> Host(string? eventStatus,
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>? registration,
        TimeSpan? registrationTimeout = null) =>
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
                var registrationClient = services.AddHttpClient("Registration")
                    .ConfigurePrimaryHttpMessageHandler(() => new RegistrationHandler(registration));
                if (registrationTimeout is { } duration)
                    registrationClient.ConfigureHttpClient(client => client.Timeout = duration);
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
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>? respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            (respond ?? throw new InvalidOperationException("This test should not call Registration."))(request, ct);
    }
}
