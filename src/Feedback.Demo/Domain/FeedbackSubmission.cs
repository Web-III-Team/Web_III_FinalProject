namespace Feedback.Api.Domain;

public sealed record FeedbackSubmission(
    Guid Id,
    Guid EventId,
    Guid AttendanceId,
    int Rating,
    string? Comment,
    DateTimeOffset SubmittedAt);
