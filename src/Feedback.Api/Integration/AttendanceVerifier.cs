using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Feedback.Api.Integration;

/// <summary>Outcome of checking an attendance record with the Attendance service.</summary>
public enum AttendanceCheck
{
    /// <summary>The record exists, belongs to the event, and belongs to the caller.</summary>
    Verified,

    /// <summary>Attendance returned 404 for the ID.</summary>
    NotFound,

    /// <summary>The record exists but its event or student doesn't match the request.</summary>
    Mismatch,

    /// <summary>Attendance refused the caller's token (401/403).</summary>
    Forbidden,

    /// <summary>Attendance is unconfigured, unreachable, slow, failing, or returned an invalid body.</summary>
    Unavailable,
}

/// <summary>Checks that a student attended an event before they can leave feedback.</summary>
public interface IAttendanceVerifier
{
    /// <summary>Checks the attendance record on behalf of the caller, forwarding the caller's bearer token.</summary>
    Task<AttendanceCheck> VerifyAsync(Guid attendanceId, Guid eventId, Guid studentId, string bearerToken, CancellationToken ct);
}

/// <summary>
/// Calls <c>GET /attendance/{id}</c> on the Attendance service (config <c>Services:Attendance:BaseUrl</c>) with the
/// caller's token, then checks the record's IDs. Fails closed: anything unexpected is
/// <see cref="AttendanceCheck.Unavailable"/>, never <see cref="AttendanceCheck.Verified"/>.
/// </summary>
public sealed class HttpAttendanceVerifier(
    HttpClient http, IConfiguration configuration, IHostEnvironment environment, ILogger<HttpAttendanceVerifier> logger)
    : IAttendanceVerifier
{
    /// <summary>The configuration key for the Attendance base URL.</summary>
    public const string BaseUrlKey = "Services:Attendance:BaseUrl";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <inheritdoc />
    public async Task<AttendanceCheck> VerifyAsync(
        Guid attendanceId, Guid eventId, Guid studentId, string bearerToken, CancellationToken ct)
    {
        if (!TryBaseUrl(out var baseUrl))
        {
            logger.LogError("Attendance verification is not configured ({Key}); rejecting feedback.", BaseUrlKey);
            return AttendanceCheck.Unavailable;
        }
        if (string.IsNullOrWhiteSpace(bearerToken)) return AttendanceCheck.Forbidden;

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(baseUrl, $"attendance/{attendanceId:D}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        try
        {
            using var response = await http.SendAsync(request, ct);
            switch (response.StatusCode)
            {
                case HttpStatusCode.NotFound: return AttendanceCheck.NotFound;
                case HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden: return AttendanceCheck.Forbidden;
                case HttpStatusCode.OK: break;
                default:
                    logger.LogWarning("Attendance returned {Status} during verification.", (int)response.StatusCode);
                    return AttendanceCheck.Unavailable;
            }

            AttendancePayload? body;
            try { body = await response.Content.ReadFromJsonAsync<AttendancePayload>(Json, ct); }
            catch (JsonException) { return AttendanceCheck.Unavailable; }

            if (body is not { Id: { } id, EventId: { } bodyEvent, StudentId: { } bodyStudent } || id != attendanceId)
                return AttendanceCheck.Unavailable;
            return bodyEvent == eventId && bodyStudent == studentId ? AttendanceCheck.Verified : AttendanceCheck.Mismatch;
        }
        catch (HttpRequestException) { return Unreachable("could not be reached"); }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { return Unreachable("timed out"); }
    }

    private AttendanceCheck Unreachable(string what)
    {
        logger.LogWarning("Attendance {What} during verification.", what);
        return AttendanceCheck.Unavailable;
    }

    private bool TryBaseUrl(out Uri baseUrl)
    {
        baseUrl = null!;
        var value = configuration[BaseUrlKey]?.Trim();
        if (!Uri.TryCreate(value, UriKind.Absolute, out var candidate) ||
            !string.IsNullOrEmpty(candidate.UserInfo) || !string.IsNullOrEmpty(candidate.Query) ||
            !string.IsNullOrEmpty(candidate.Fragment)) return false;
        var localHttp = (environment.IsDevelopment() || environment.IsEnvironment("Testing"))
            && candidate.Scheme == Uri.UriSchemeHttp && candidate.IsLoopback;
        if (candidate.Scheme != Uri.UriSchemeHttps && !localHttp) return false;
        baseUrl = new Uri(candidate.AbsoluteUri.TrimEnd('/') + "/");
        return true;
    }

    // Mirrors Attendance.Api.Contracts.AttendanceResponse; nullable so missing fields are detected.
    private sealed record AttendancePayload(Guid? Id, Guid? EventId, Guid? RegistrationId, Guid? StudentId, DateTimeOffset? CheckedInAt);
}

/// <summary>
/// Development-only verifier that accepts every record without calling Attendance. Registered only when
/// <c>Feedback:AllowUnverifiedAttendance=true</c> and the environment is Development.
/// </summary>
public sealed class UnverifiedDevelopmentAttendanceVerifier(ILogger<UnverifiedDevelopmentAttendanceVerifier> logger)
    : IAttendanceVerifier
{
    /// <inheritdoc />
    public Task<AttendanceCheck> VerifyAsync(Guid attendanceId, Guid eventId, Guid studentId, string bearerToken, CancellationToken ct)
    {
        logger.LogWarning("Attendance verification skipped (Development opt-in Feedback:AllowUnverifiedAttendance).");
        return Task.FromResult(AttendanceCheck.Verified);
    }
}
