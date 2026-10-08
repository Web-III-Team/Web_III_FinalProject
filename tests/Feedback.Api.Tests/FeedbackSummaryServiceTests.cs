using System.Text.Json;
using Feedback.Api.Application;
using Feedback.Api.Contracts;
using Feedback.Api.Domain;
using Feedback.Api.Repositories;

namespace Feedback.Api.Tests;

public sealed class FeedbackSummaryServiceTests
{
    private static readonly Guid EventId = Guid.Parse("11111111-1111-4111-8111-111111111111");

    [Fact]
    public async Task EmptyFeedback_ReturnsNullAverageAndFiveZeroCounts()
    {
        var summary = await CreateService().GetSummaryAsync(EventId);

        Assert.Equal(EventId, summary.EventId);
        Assert.Equal(0, summary.ResponseCount);
        Assert.Null(summary.AverageRating);
        Assert.All(summary.RatingCounts.Values, count => Assert.Equal(0, count));
        AssertCountInvariants(summary);
    }

    [Fact]
    public async Task RepeatedRatings_ReturnsBreakdownAndUnroundedAverage()
    {
        var summary = await CreateService(5, 5, 3).GetSummaryAsync(EventId);

        Assert.Equal(3, summary.ResponseCount);
        Assert.Equal(new[] { 0, 0, 1, 0, 2 }, CountsInRatingOrder(summary));
        AssertAverage(4.333333333333333, summary.AverageRating);
        AssertCountInvariants(summary);
    }

    [Fact]
    public async Task AllRatings_CountsEachRatingAndCalculatesAverage()
    {
        var summary = await CreateService(1, 2, 3, 4, 5).GetSummaryAsync(EventId);

        Assert.Equal(5, summary.ResponseCount);
        Assert.Equal(new[] { 1, 1, 1, 1, 1 }, CountsInRatingOrder(summary));
        AssertAverage(3, summary.AverageRating);
        AssertCountInvariants(summary);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public async Task SingleRating_PopulatesOnlyItsOwnBucket(int rating)
    {
        var summary = await CreateService(rating).GetSummaryAsync(EventId);

        Assert.Equal(1, summary.ResponseCount);
        Assert.Equal(1, summary.RatingCounts[rating.ToString()]);
        AssertAverage(rating, summary.AverageRating);
        AssertCountInvariants(summary);
    }

    [Fact]
    public async Task ForwardsEventAndCancellationTokenToRepository()
    {
        using var cancellation = new CancellationTokenSource();
        var repository = new StubRepository([]);
        var service = new FeedbackSummaryService(repository);

        var summary = await service.GetSummaryAsync(EventId, cancellation.Token);

        Assert.Equal(EventId, repository.RequestedEventId);
        Assert.Equal(cancellation.Token, repository.RequestedCancellationToken);
        Assert.Equal(1, repository.CallCount);
        Assert.Equal(EventId, summary.EventId);
    }

    [Fact]
    public async Task ResponseSerialization_PreservesFiveStringKeysAndNullAverage()
    {
        var summary = await CreateService().GetSummaryAsync(EventId);
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(summary, JsonSerializerOptions.Web));
        var root = json.RootElement;

        Assert.Equal(EventId, root.GetProperty("eventId").GetGuid());
        Assert.Equal(0, root.GetProperty("responseCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("averageRating").ValueKind);
        var counts = root.GetProperty("ratingCounts");
        Assert.Equal(new[] { "1", "2", "3", "4", "5" },
            counts.EnumerateObject().Select(property => property.Name).Order());
        Assert.All(counts.EnumerateObject(), property => Assert.Equal(0, property.Value.GetInt32()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task InvalidStoredRating_RejectsInvalidSummary(int rating)
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService(rating).GetSummaryAsync(EventId));
    }

    private static FeedbackSummaryService CreateService(params int[] ratings) =>
        new(new StubRepository(ratings.Select(rating => new FeedbackSubmission(
            Guid.NewGuid(), EventId, Guid.NewGuid(), rating, null, DateTimeOffset.UnixEpoch)).ToArray()));

    private static int[] CountsInRatingOrder(FeedbackSummaryResponse summary) =>
        new[] { "1", "2", "3", "4", "5" }.Select(key => summary.RatingCounts[key]).ToArray();

    private static void AssertCountInvariants(FeedbackSummaryResponse summary)
    {
        Assert.Equal(new[] { "1", "2", "3", "4", "5" }, summary.RatingCounts.Keys.Order());
        Assert.All(summary.RatingCounts.Values, count => Assert.True(count >= 0));
        Assert.Equal(summary.ResponseCount, summary.RatingCounts.Values.Sum());
    }

    private static void AssertAverage(double expected, double? actual)
    {
        Assert.NotNull(actual);
        Assert.InRange(Math.Abs(expected - actual.Value), 0, 1e-12);
    }

    private sealed class StubRepository(IReadOnlyList<FeedbackSubmission> submissions) : IFeedbackRepository
    {
        public Guid? RequestedEventId { get; private set; }
        public CancellationToken RequestedCancellationToken { get; private set; }
        public int CallCount { get; private set; }

        public Task<IReadOnlyList<FeedbackSubmission>> ListForEventAsync(
            Guid eventId, CancellationToken cancellationToken)
        {
            RequestedEventId = eventId;
            RequestedCancellationToken = cancellationToken;
            CallCount++;
            return Task.FromResult(submissions);
        }
    }
}
