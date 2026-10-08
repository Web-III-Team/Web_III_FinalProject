using Feedback.Api.Domain;

namespace Feedback.Api.Repositories;

public interface IFeedbackRepository
{
    /// <summary>Returns only submissions belonging to the requested event.</summary>
    Task<IReadOnlyList<FeedbackSubmission>> ListForEventAsync(
        Guid eventId, CancellationToken cancellationToken);
}
