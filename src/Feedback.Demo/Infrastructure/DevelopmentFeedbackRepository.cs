using Feedback.Api.Domain;
using Feedback.Api.Repositories;

namespace Feedback.Api.Infrastructure;

/// <summary>
/// Fictional, nonpersistent data for an explicitly enabled Development demo only.
/// This repository must never be used as a fallback for failed database access.
/// </summary>
public sealed class DevelopmentFeedbackRepository : IFeedbackRepository
{
    private static readonly Guid WorkshopEventId = Guid.Parse("11111111-1111-4111-8111-111111111111");
    private static readonly Guid OtherEventId = Guid.Parse("22222222-2222-4222-8222-222222222222");

    private static readonly FeedbackSubmission[] Samples =
    [
        new(Guid.Parse("30000000-0000-4000-8000-000000000001"), WorkshopEventId,
            Guid.Parse("20000000-0000-4000-8000-000000000001"), 5, "Useful workshop",
            new DateTimeOffset(2026, 10, 8, 12, 0, 0, TimeSpan.Zero)),
        new(Guid.Parse("30000000-0000-4000-8000-000000000002"), WorkshopEventId,
            Guid.Parse("20000000-0000-4000-8000-000000000002"), 5, null,
            new DateTimeOffset(2026, 10, 8, 12, 1, 0, TimeSpan.Zero)),
        new(Guid.Parse("30000000-0000-4000-8000-000000000003"), WorkshopEventId,
            Guid.Parse("20000000-0000-4000-8000-000000000003"), 3, "More examples please",
            new DateTimeOffset(2026, 10, 8, 12, 2, 0, TimeSpan.Zero)),
        new(Guid.Parse("30000000-0000-4000-8000-000000000004"), OtherEventId,
            Guid.Parse("20000000-0000-4000-8000-000000000004"), 1, "Separate event",
            new DateTimeOffset(2026, 10, 8, 13, 0, 0, TimeSpan.Zero))
    ];

    public Task<IReadOnlyList<FeedbackSubmission>> ListForEventAsync(
        Guid eventId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<FeedbackSubmission> result = Samples.Where(item => item.EventId == eventId).ToArray();
        return Task.FromResult(result);
    }
}
