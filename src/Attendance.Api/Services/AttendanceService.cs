using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Attendance.Api.Contracts;
using Attendance.Domain.Entities;
using Attendance.Domain.Services;
using ClubEvents.Contracts.Registration;

namespace Attendance.Api.Services;

public sealed class AttendanceService(IAttendanceRecordRepository records, IHttpClientFactory clients,
    IConfiguration config, TimeProvider clock, IHostEnvironment environment)
{
    public async Task<(AttendanceResponse? Value, ApiErrorResponse? Error)> CheckInAsync(
        Guid eventId, Guid registrationId, string accessToken, CancellationToken ct)
    {
        if (eventId == Guid.Empty || registrationId == Guid.Empty)
            return (null, new(400, "Event and registration IDs are required.", "invalid_check_in"));
        var baseUrl = config["Registration:BaseUrl"];
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && uri.Host == "localhost")
                && !environment.IsLocalAspireEndpoint(uri, "registration")))
            return (null, new(503, "Registration is not configured.", "dependency_unavailable"));
        RegistrationLookupContract? registration;
        try
        {
            using var client = clients.CreateClient("Registration");
            client.BaseAddress = uri;
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/registrations/{registrationId}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var response = await client.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return (null, new(404, "Registration not found.", "registration_not_found"));
            if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized)
                return (null, new(403, "Registration access denied.", "registration_access_denied"));
            if (!response.IsSuccessStatusCode)
                return (null, new(503, "Registration is unavailable.", "dependency_unavailable"));
            registration = await response.Content.ReadFromJsonAsync<RegistrationLookupContract>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        { return (null, new(503, "Registration is unavailable.", "dependency_unavailable")); }
        if (registration?.Id != registrationId || registration.EventId != eventId ||
            registration.StudentId == Guid.Empty || !string.Equals(registration.Status, "active", StringComparison.OrdinalIgnoreCase))
            return (null, new(409, "Registration is not eligible for this event.", "registration_ineligible"));
        var result = await records.TryAddAsync(eventId, registrationId, registration.StudentId, clock.GetUtcNow(), ct);
        return result.Result switch
        {
            CheckInWriteResult.Created => (Map(result.Record!), null),
            CheckInWriteResult.Duplicate => (null, new(409, "Already checked in.", "duplicate_check_in")),
            CheckInWriteResult.SessionMissing => (null, new(404, "Session not found.", "session_not_found")),
            CheckInWriteResult.SessionClosed => (null, new(409, "Session is closed.", "session_closed")),
            _ => throw new InvalidOperationException("Unknown check-in result.")
        };
    }
    public async Task<AttendanceResponse?> GetAsync(Guid id, CancellationToken ct)
    {
        var record = await records.GetAsync(id, ct);
        return record is null ? null : Map(record);
    }
    private static AttendanceResponse Map(AttendanceRecord x) =>
        new(x.Id, x.EventId, x.RegistrationId, x.StudentId, x.CheckedInAt);
}
