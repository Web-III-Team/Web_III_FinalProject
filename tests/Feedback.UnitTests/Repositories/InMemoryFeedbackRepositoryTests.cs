using Feedback.Data.Repositories;
using Feedback.Domain.Entities;
using Xunit;

namespace Feedback.UnitTests.Repositories;

public sealed class InMemoryFeedbackRepositoryTests
{
    private static FeedbackSubmission Make(Guid? attendanceId = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), attendanceId ?? Guid.NewGuid(), 4, "Good");

    [Fact]
    public async Task TryAddAsync_NewSubmission_ReturnsTrue()
    {
        var repo = new InMemoryFeedbackRepository();
        var result = await repo.TryAddAsync(Make(), CancellationToken.None);
        Assert.True(result);
    }

    [Fact]
    public async Task TryAddAsync_DuplicateAttendanceId_ReturnsFalse()
    {
        var repo = new InMemoryFeedbackRepository();
        var attendanceId = Guid.NewGuid();
        await repo.TryAddAsync(Make(attendanceId), CancellationToken.None);
        var result = await repo.TryAddAsync(Make(attendanceId), CancellationToken.None);
        Assert.False(result);
    }

    [Fact]
    public async Task GetAsync_ExistingId_ReturnsFeedback()
    {
        var repo = new InMemoryFeedbackRepository();
        var submission = Make();
        await repo.TryAddAsync(submission, CancellationToken.None);
        var fetched = await repo.GetAsync(submission.Id, CancellationToken.None);
        Assert.NotNull(fetched);
        Assert.Equal(submission.Id, fetched.Id);
    }

    [Fact]
    public async Task ListForEventAsync_ReturnsOnlyMatchingEvent()
    {
        var repo = new InMemoryFeedbackRepository();
        var eventId = Guid.NewGuid();
        var s1 = new FeedbackSubmission(Guid.NewGuid(), eventId, Guid.NewGuid(), 5, null);
        var s2 = new FeedbackSubmission(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 3, null);
        await repo.TryAddAsync(s1, CancellationToken.None);
        await repo.TryAddAsync(s2, CancellationToken.None);

        var results = await repo.ListForEventAsync(eventId, CancellationToken.None);
        Assert.Single(results);
        Assert.Equal(eventId, results[0].EventId);
    }
}
