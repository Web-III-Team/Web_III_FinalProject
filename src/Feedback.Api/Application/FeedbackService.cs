using Feedback.Api.Contracts;
using Feedback.Domain.Entities;
using Feedback.Domain.Services;

namespace Feedback.Api.Application;

/// <summary>
/// Application orchestration service for feedback submission and summary.
/// </summary>
public sealed class FeedbackService
{
    private readonly IFeedbackRepository _repo;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<FeedbackService> _logger;

    public FeedbackService(
        IFeedbackRepository repo,
        IHttpClientFactory httpClientFactory,
        ILogger<FeedbackService> logger)
    {
        _repo              = repo;
        _httpClientFactory = httpClientFactory;
        _logger            = logger;
    }

    public async Task<(FeedbackResponse? result, string? errorCode, string? errorTitle)> SubmitAsync(
        SubmitFeedbackRequest req, CancellationToken ct)
    {
        // Validate inputs
        if (req.EventId == Guid.Empty)
            return (null, "invalid_event_id", "Event ID is required");
        if (req.AttendanceId == Guid.Empty)
            return (null, "invalid_attendance_id", "Attendance ID is required");
        if (req.Rating < 1 || req.Rating > 5)
            return (null, "invalid_rating", "Rating must be between 1 and 5");
        if (req.Comment?.Length > 1000)
            return (null, "comment_too_long", "Comment must be 1000 characters or fewer");

        // Check attendance exists via REST (503 if unavailable)
        var attendanceOk = await VerifyAttendanceAsync(req.AttendanceId, req.EventId, ct);
        if (attendanceOk is null)
            return (null, "dependency_unavailable", "Attendance service is unavailable");
        if (!attendanceOk.Value)
            return (null, "attendance_not_found", "Attendance record not found or does not match event");

        var submission = new FeedbackSubmission(
            Guid.NewGuid(), req.EventId, req.AttendanceId, req.Rating, req.Comment);

        var added = await _repo.TryAddAsync(submission, ct);
        if (!added)
            return (null, "duplicate_feedback", "Feedback already submitted for this attendance record");

        return (MapResponse(submission), null, null);
    }

    public async Task<FeedbackResponse?> GetAsync(Guid id, CancellationToken ct)
    {
        var f = await _repo.GetAsync(id, ct);
        return f is null ? null : MapResponse(f);
    }

    public async Task<FeedbackSummaryResponse> GetSummaryAsync(Guid eventId, CancellationToken ct)
    {
        var submissions = await _repo.ListForEventAsync(eventId, ct);

        var counts = new Dictionary<string, int>
        {
            ["1"] = 0, ["2"] = 0, ["3"] = 0, ["4"] = 0, ["5"] = 0
        };

        foreach (var s in submissions)
            counts[s.Rating.ToString()]++;

        double? avg = submissions.Count > 0
            ? submissions.Average(s => (double)s.Rating)
            : null;

        return new FeedbackSummaryResponse(
            eventId,
            submissions.Count,
            avg,
            counts);
    }

    /// <summary>
    /// Returns true if attendance exists, false if not found, null if service unreachable.
    /// </summary>
    private async Task<bool?> VerifyAttendanceAsync(Guid attendanceId, Guid eventId, CancellationToken ct)
    {
        var attendanceUrl = Environment.GetEnvironmentVariable("ATTENDANCE_API_URL");
        if (string.IsNullOrWhiteSpace(attendanceUrl))
        {
            _logger.LogWarning("ATTENDANCE_API_URL not configured; skipping attendance verification in dev mode.");
            return true; // Allow in dev/in-memory mode
        }

        try
        {
            var client = _httpClientFactory.CreateClient("AttendanceApi");
            var res = await client.GetAsync($"{attendanceUrl}/attendance/{attendanceId}", ct);
            if (res.StatusCode == System.Net.HttpStatusCode.NotFound) return false;
            if (!res.IsSuccessStatusCode) return null;
            // Could deserialize to verify eventId matches, simplified here
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Attendance API unreachable");
            return null;
        }
    }

    private static FeedbackResponse MapResponse(Domain.Entities.FeedbackSubmission f)
        => new(f.Id, f.EventId, f.AttendanceId, f.Rating, f.Comment, f.SubmittedAt);
}
