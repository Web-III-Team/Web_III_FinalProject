using Feedback.Domain.Entities;

namespace Feedback.Domain.Services;

public interface IFeedbackRepository
{
    Task<FeedbackSubmission?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<FeedbackSubmission>> ListForEventAsync(Guid eventId, CancellationToken ct);

    /// <summary>Returns false if a submission for this attendanceId already exists.</summary>
    Task<bool> TryAddAsync(FeedbackSubmission feedback, CancellationToken ct);
}
