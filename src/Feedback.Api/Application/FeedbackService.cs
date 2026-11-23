using Feedback.Api.Contracts;
using Feedback.Api.Integration;
using Feedback.Domain.Entities;
using Feedback.Domain.Services;

namespace Feedback.Api.Application;

/// <summary>
/// Application orchestration service for feedback submission and summary.
/// </summary>
public sealed class FeedbackService
{
    private readonly IFeedbackRepository _repo;
    private readonly IAttendanceVerifier _attendance;

    public FeedbackService(IFeedbackRepository repo, IAttendanceVerifier attendance)
    {
        _repo       = repo;
        _attendance = attendance;
    }

    /// <summary>
    /// Submits feedback for the caller. <paramref name="studentId"/> and <paramref name="bearerToken"/> come from
    /// the validated request token, never from the request body.
    /// </summary>
    public async Task<(FeedbackResponse? result, string? errorCode, string? errorTitle)> SubmitAsync(
        SubmitFeedbackRequest req, Guid studentId, string bearerToken, CancellationToken ct)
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

        // The caller must have attended this event: checked with Attendance using the caller's own token.
        if (studentId == Guid.Empty)
            return (null, "attendance_forbidden", "You can only leave feedback for your own attendance");
        switch (await _attendance.VerifyAsync(req.AttendanceId, req.EventId, studentId, bearerToken, ct))
        {
            case AttendanceCheck.Verified:
                break;
            case AttendanceCheck.Forbidden:
                return (null, "attendance_forbidden", "You can only leave feedback for your own attendance");
            case AttendanceCheck.Unavailable:
                return (null, "dependency_unavailable", "Attendance service is unavailable");
            default:
                return (null, "attendance_not_found", "Attendance record not found or does not match event");
        }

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

    private static FeedbackResponse MapResponse(Domain.Entities.FeedbackSubmission f)
        => new(f.Id, f.EventId, f.AttendanceId, f.Rating, f.Comment, f.SubmittedAt);
}
