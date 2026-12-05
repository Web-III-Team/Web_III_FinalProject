using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Attendance.Api.Contracts;
using Attendance.Domain.Entities;
using Attendance.Domain.Services;
using ClubEvents.Contracts.Events;

namespace Attendance.Api.Services;

public sealed class CheckInSessionService(ICheckInSessionRepository repository, IHttpClientFactory clients,
    IConfiguration config, TimeProvider clock, IHostEnvironment environment)
{
    public async Task<(SessionResponse? Value, ApiErrorResponse? Error)> OpenAsync(Guid eventId, string accessToken, CancellationToken ct)
    {
        if (eventId == Guid.Empty) return (null, new(400, "Event ID is required.", "invalid_event_id"));
        var baseUrl = config["EventPlanning:BaseUrl"];
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) ||
            !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment) ||
            (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback
                 && (environment.IsDevelopment() || environment.IsEnvironment("Testing")))
                 && !environment.IsLocalAspireEndpoint(uri, "events")))
            return (null, new(503, "Event Planning is not configured.", "dependency_unavailable"));
        try
        {
            using var client = clients.CreateClient("EventPlanning");
            client.BaseAddress = uri;
            using var lookup = new HttpRequestMessage(HttpMethod.Get, $"/events/{eventId}");
            lookup.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var response = await client.SendAsync(lookup, ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return (null, new(404, "Event does not exist.", "event_not_found"));
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                return (null, new(403, "Event Planning access denied.", "event_access_denied"));
            if (!response.IsSuccessStatusCode)
                return (null, new(503, "Event Planning is unavailable.", "dependency_unavailable"));
            var info = await response.Content.ReadFromJsonAsync<EventStatusContract>(cancellationToken: ct);
            if (info?.Id != eventId || string.IsNullOrWhiteSpace(info.Status))
                return (null, new(503, "Event Planning is unavailable.", "dependency_unavailable"));
            if (!string.Equals(info.Status, "published", StringComparison.OrdinalIgnoreCase))
                return (null, new(409, "Event must be published.", "event_not_published"));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        { return (null, new(503, "Event Planning is unavailable.", "dependency_unavailable")); }
        var session = new CheckInSession(eventId, clock.GetUtcNow());
        if (!await repository.TryAddAsync(session, ct))
            return (null, new(409, "Session already exists.", "session_exists"));
        return (Map(session), null);
    }
    public async Task<SessionResponse?> GetAsync(Guid eventId, CancellationToken ct)
    {
        var session = await repository.GetAsync(eventId, ct);
        return session is null ? null : Map(session);
    }
    public async Task<SessionResponse?> CloseAsync(Guid eventId, CancellationToken ct)
    {
        var session = await repository.CloseAsync(eventId, clock.GetUtcNow(), ct);
        return session is null ? null : Map(session);
    }
    private static SessionResponse Map(CheckInSession x) => new(x.EventId, x.Status, x.OpenedAt, x.ClosedAt);
}
