namespace Feedback.Api.Contracts;

public sealed record FeedbackSummaryResponse(
    Guid EventId,
    int ResponseCount,
    double? AverageRating,
    IReadOnlyDictionary<string, int> RatingCounts);
