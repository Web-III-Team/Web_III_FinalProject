using Feedback.Api.Application;
using Feedback.Api.Infrastructure;
using Feedback.Api.Repositories;

namespace Feedback.Api.Tests;

public sealed class DevelopmentFeedbackRepositoryTests
{
    private static readonly Guid WorkshopEventId = Guid.Parse("11111111-1111-4111-8111-111111111111");
    private static readonly Guid OtherEventId = Guid.Parse("22222222-2222-4222-8222-222222222222");
    private static readonly Guid UnknownEventId = Guid.Parse("99999999-9999-4999-8999-999999999999");

    [Fact]
    public async Task Samples_AreDeterministicAcrossInstancesAndReads()
    {
        IFeedbackRepository repository = new DevelopmentFeedbackRepository();
        var first = await repository.ListForEventAsync(WorkshopEventId, CancellationToken.None);
        var repeated = await repository.ListForEventAsync(WorkshopEventId, CancellationToken.None);
        var anotherInstance = await new DevelopmentFeedbackRepository()
            .ListForEventAsync(WorkshopEventId, CancellationToken.None);

        Assert.Equal(first.ToArray(), repeated.ToArray());
        Assert.Equal(first.ToArray(), anotherInstance.ToArray());
        Assert.Equal(new[] { 5, 5, 3 }, first.Select(item => item.Rating));
        Assert.Equal(Guid.Parse("30000000-0000-4000-8000-000000000001"), first[0].Id);
        Assert.Equal(new DateTimeOffset(2026, 10, 8, 12, 0, 0, TimeSpan.Zero), first[0].SubmittedAt);
        Assert.Null(first[1].Comment);
    }

    [Fact]
    public async Task FiltersEventsWithoutLeakingOtherSubmissions()
    {
        IFeedbackRepository repository = new DevelopmentFeedbackRepository();
        var workshop = await repository.ListForEventAsync(WorkshopEventId, CancellationToken.None);
        var other = await repository.ListForEventAsync(OtherEventId, CancellationToken.None);

        Assert.Equal(3, workshop.Count);
        Assert.All(workshop, item => Assert.Equal(WorkshopEventId, item.EventId));
        var submission = Assert.Single(other);
        Assert.Equal(OtherEventId, submission.EventId);
        Assert.Equal(1, submission.Rating);
        Assert.DoesNotContain(workshop, item => item.Id == submission.Id);
    }

    [Fact]
    public async Task UnknownEvent_ReturnsEmptyRepositoryResultAndSummary()
    {
        var repository = new DevelopmentFeedbackRepository();
        Assert.Empty(await repository.ListForEventAsync(UnknownEventId, CancellationToken.None));
        var summary = await new FeedbackSummaryService(repository).GetSummaryAsync(UnknownEventId);

        Assert.Equal(UnknownEventId, summary.EventId);
        Assert.Equal(0, summary.ResponseCount);
        Assert.Null(summary.AverageRating);
        Assert.Equal(new[] { "1", "2", "3", "4", "5" }, summary.RatingCounts.Keys.Order());
        Assert.All(summary.RatingCounts.Values, count => Assert.Equal(0, count));
    }

    [Fact]
    public async Task WorkshopSummary_HasRepeatedRatingsAllBucketsAndUnroundedAverage()
    {
        var service = new FeedbackSummaryService(new DevelopmentFeedbackRepository());
        var summary = await service.GetSummaryAsync(WorkshopEventId);

        Assert.Equal(WorkshopEventId, summary.EventId);
        Assert.Equal(3, summary.ResponseCount);
        Assert.Equal(new[] { "1", "2", "3", "4", "5" }, summary.RatingCounts.Keys.Order());
        Assert.Equal(new[] { 0, 0, 1, 0, 2 },
            summary.RatingCounts.OrderBy(pair => pair.Key).Select(pair => pair.Value));
        Assert.All(summary.RatingCounts.Values, count => Assert.True(count >= 0));
        Assert.Equal(summary.ResponseCount, summary.RatingCounts.Values.Sum());
        Assert.NotNull(summary.AverageRating);
        Assert.InRange(Math.Abs(summary.AverageRating.Value - 13d / 3), 0, 1e-12);

        var other = await service.GetSummaryAsync(OtherEventId);
        Assert.Equal(1, other.ResponseCount);
        Assert.Equal(1d, other.AverageRating);
        Assert.Equal(1, other.RatingCounts["1"]);
        Assert.Equal(0, other.RatingCounts["5"]);
    }

    [Fact]
    public async Task CancelledRead_ObservesCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        IFeedbackRepository repository = new DevelopmentFeedbackRepository();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => repository.ListForEventAsync(WorkshopEventId, cancellation.Token));
    }
}
