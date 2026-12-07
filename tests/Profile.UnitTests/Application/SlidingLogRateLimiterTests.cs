using System.Threading.RateLimiting;
using Profile.Api.Security;
using Profile.Domain.Services;
using Profile.Tests.Support;

namespace Profile.UnitTests.Application;

/// <summary>The per-user window behind the upload limit (M5-08). Time moves only through the fake clock.</summary>
public sealed class SlidingLogRateLimiterTests
{
    private readonly FixedTimeProvider _clock = new(new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero));

    private SlidingLogRateLimiter Limiter(int limit = 3) => new(limit, TimeSpan.FromHours(1), _clock);

    private static TimeSpan RetryAfter(RateLimitLease lease) =>
        lease.TryGetMetadata(MetadataName.RetryAfter, out var value) ? value : throw new InvalidOperationException("no Retry-After");

    [Fact]
    public void Rules_AreTenUploadsPerHour()
    {
        Assert.Equal(10, ProfileImageRules.MaxUploadsPerWindow);
        Assert.Equal(TimeSpan.FromHours(1), ProfileImageRules.UploadWindow);
    }

    [Fact]
    public void AttemptAcquire_UpToTheLimit_IsGranted()
    {
        var limiter = Limiter();

        for (var i = 0; i < 3; i++) Assert.True(limiter.AttemptAcquire().IsAcquired);
    }

    [Fact]
    public void AttemptAcquire_OverTheLimit_IsRejectedWithRetryAfter()
    {
        var limiter = Limiter();
        for (var i = 0; i < 3; i++) limiter.AttemptAcquire();

        var lease = limiter.AttemptAcquire();

        Assert.False(lease.IsAcquired);
        Assert.Equal(TimeSpan.FromHours(1), RetryAfter(lease));
    }

    [Fact]
    public void RetryAfter_CountsDownFromTheOldestAttempt()
    {
        var limiter = Limiter();
        limiter.AttemptAcquire();                       // 12:00
        _clock.Advance(TimeSpan.FromMinutes(20));
        limiter.AttemptAcquire();                       // 12:20
        limiter.AttemptAcquire();                       // 12:20
        _clock.Advance(TimeSpan.FromMinutes(10));       // 12:30

        Assert.Equal(TimeSpan.FromMinutes(30), RetryAfter(limiter.AttemptAcquire()));
    }

    [Fact]
    public void Window_Slides_OnePermitReturnsWhenTheOldestAttemptExpires()
    {
        var limiter = Limiter();
        limiter.AttemptAcquire();                       // 12:00
        _clock.Advance(TimeSpan.FromMinutes(30));
        limiter.AttemptAcquire();                       // 12:30
        limiter.AttemptAcquire();                       // 12:30

        _clock.Advance(TimeSpan.FromMinutes(29));       // 12:59, still full
        Assert.False(limiter.AttemptAcquire().IsAcquired);

        _clock.Advance(TimeSpan.FromMinutes(1));        // 13:00, the 12:00 attempt expires
        Assert.True(limiter.AttemptAcquire().IsAcquired);
        Assert.False(limiter.AttemptAcquire().IsAcquired);
    }

    [Fact]
    public void RejectedAttempts_DoNotExtendTheWait()
    {
        var limiter = Limiter(limit: 1);
        limiter.AttemptAcquire();
        for (var i = 0; i < 5; i++) limiter.AttemptAcquire();

        _clock.Advance(TimeSpan.FromHours(1));

        Assert.True(limiter.AttemptAcquire().IsAcquired);
    }

    [Fact]
    public void Statistics_ReportAvailablePermitsAndCounts()
    {
        var limiter = Limiter();
        limiter.AttemptAcquire();
        limiter.AttemptAcquire();

        var stats = limiter.GetStatistics();

        Assert.Equal(1, stats.CurrentAvailablePermits);
        Assert.Equal(2, stats.TotalSuccessfulLeases);
        Assert.Equal(0, stats.TotalFailedLeases);
    }

    [Fact]
    public void IdleDuration_IsNullWhileAttemptsAreInsideTheWindow()
    {
        var limiter = Limiter();
        limiter.AttemptAcquire();
        Assert.Null(limiter.IdleDuration);

        _clock.Advance(TimeSpan.FromHours(2));
        Assert.NotNull(limiter.IdleDuration);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_RejectsNonPositiveLimit(int limit)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SlidingLogRateLimiter(limit, TimeSpan.FromHours(1), _clock));
    }
}
