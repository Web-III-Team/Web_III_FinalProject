using Feedback.Domain.Entities;
using Feedback.Domain.Services;

namespace Feedback.Data.Repositories;

/// <summary>
/// In-memory repository for development and unit testing.
/// Preserves the existing development demo behaviour.
/// </summary>
public sealed class InMemoryFeedbackRepository : IFeedbackRepository
{
    private readonly List<FeedbackSubmission> _submissions = new();

    public Task<FeedbackSubmission?> GetAsync(Guid id, CancellationToken ct)
        => Task.FromResult(_submissions.FirstOrDefault(f => f.Id == id));

    public Task<IReadOnlyList<FeedbackSubmission>> ListForEventAsync(Guid eventId, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<FeedbackSubmission>>(
            _submissions.Where(f => f.EventId == eventId).ToList());

    public Task<bool> TryAddAsync(FeedbackSubmission feedback, CancellationToken ct)
    {
        if (_submissions.Any(f => f.AttendanceId == feedback.AttendanceId))
            return Task.FromResult(false);
        _submissions.Add(feedback);
        return Task.FromResult(true);
    }
}
