using Feedback.Domain.Entities;
using Feedback.Domain.Exceptions;
using Xunit;

namespace Feedback.UnitTests.Domain;

public sealed class FeedbackSubmissionTests
{
    private static readonly Guid Id          = Guid.NewGuid();
    private static readonly Guid EventId     = Guid.NewGuid();
    private static readonly Guid AttendanceId = Guid.NewGuid();

    [Fact]
    public void Constructor_ValidArgs_Creates()
    {
        var f = new FeedbackSubmission(Id, EventId, AttendanceId, 5, "Great!");
        Assert.Equal(5, f.Rating);
        Assert.Equal("Great!", f.Comment);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void Constructor_InvalidRating_Throws(int rating)
        => Assert.Throws<FeedbackDomainException>(
            () => new FeedbackSubmission(Id, EventId, AttendanceId, rating, null));

    [Fact]
    public void Constructor_EmptyEventId_Throws()
        => Assert.Throws<FeedbackDomainException>(
            () => new FeedbackSubmission(Id, Guid.Empty, AttendanceId, 3, null));

    [Fact]
    public void Constructor_CommentOver1000Chars_Throws()
        => Assert.Throws<FeedbackDomainException>(
            () => new FeedbackSubmission(Id, EventId, AttendanceId, 3, new string('x', 1001)));

    [Fact]
    public void Constructor_NullComment_Allowed()
    {
        var f = new FeedbackSubmission(Id, EventId, AttendanceId, 3, null);
        Assert.Null(f.Comment);
    }

    [Fact]
    public void Constructor_WhitespaceComment_NormalisedToNull()
    {
        var f = new FeedbackSubmission(Id, EventId, AttendanceId, 3, "   ");
        Assert.Null(f.Comment);
    }
}
