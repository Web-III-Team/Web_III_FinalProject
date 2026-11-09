using Attendance.Domain.Entities;

namespace Attendance.UnitTests;

public sealed class CheckInSessionTests
{
    [Fact]
    public void CloseIsIdempotentAndPreservesFirstTimestamp()
    {
        var opened = new DateTimeOffset(2026, 11, 5, 12, 0, 0, TimeSpan.Zero);
        var session = new CheckInSession(Guid.NewGuid(), opened);
        Assert.Equal("open", session.Status);
        Assert.True(session.Close(opened.AddMinutes(10)));
        Assert.False(session.Close(opened.AddMinutes(20)));
        Assert.Equal(opened.AddMinutes(10), session.ClosedAt);
        Assert.Equal("closed", session.Status);
    }
    [Fact]
    public void EmptyEventIdIsRejected() =>
        Assert.Throws<ArgumentException>(() => new CheckInSession(Guid.Empty, DateTimeOffset.UtcNow));
}
