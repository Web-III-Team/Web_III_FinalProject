using Feedback.Domain.Exceptions;

namespace Feedback.Domain.Entities;

public sealed class FeedbackSubmission
{
    public Guid Id { get; private set; }
    public Guid EventId { get; private set; }
    public Guid AttendanceId { get; private set; }
    public int Rating { get; private set; }
    public string? Comment { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }

    // EF Core constructor
    private FeedbackSubmission() { Id = Guid.Empty; }

    public FeedbackSubmission(
        Guid id,
        Guid eventId,
        Guid attendanceId,
        int rating,
        string? comment)
    {
        if (id == Guid.Empty)          throw new FeedbackDomainException("ID must not be empty.", "invalid_id");
        if (eventId == Guid.Empty)     throw new FeedbackDomainException("Event ID is required.", "invalid_event_id");
        if (attendanceId == Guid.Empty) throw new FeedbackDomainException("Attendance ID is required.", "invalid_attendance_id");
        if (rating < 1 || rating > 5)  throw new FeedbackDomainException("Rating must be between 1 and 5.", "invalid_rating");
        if (comment?.Length > 1000)    throw new FeedbackDomainException("Comment must be 1000 characters or fewer.", "comment_too_long");

        Id           = id;
        EventId      = eventId;
        AttendanceId = attendanceId;
        Rating       = rating;
        Comment      = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        SubmittedAt  = DateTimeOffset.UtcNow;
    }
}
