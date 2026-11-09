namespace Feedback.Api.Contracts;

public sealed record SubmitFeedbackRequest(
    Guid EventId,
    Guid AttendanceId,
    int Rating,
    string? Comment);

public sealed record FeedbackResponse(
    Guid Id,
    Guid EventId,
    Guid AttendanceId,
    int Rating,
    string? Comment,
    DateTimeOffset SubmittedAt);

public sealed record FeedbackSummaryResponse(
    Guid EventId,
    int ResponseCount,
    double? AverageRating,
    IReadOnlyDictionary<string, int> RatingCounts);

public sealed record ApiErrorResponse(
    int Status,
    string Title,
    string Code);
