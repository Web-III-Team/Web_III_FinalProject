using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Profile.Api.Contracts;
using Profile.Domain.Services;

namespace Profile.Api.Security;

/// <summary>
/// Per-user upload throttling for <c>PUT /profiles/{userId}/picture</c> (M5-08, #98), built on ASP.NET Core's rate
/// limiting middleware. Each signed-in user gets <see cref="ProfileImageRules.MaxUploadsPerWindow"/> attempts per
/// sliding <see cref="ProfileImageRules.UploadWindow"/>. Over the limit the endpoint never runs, so the saved
/// picture is unchanged, and the response is 429 with a <c>Retry-After</c> header.
/// </summary>
public static class UploadRateLimiting
{
    /// <summary>The policy name applied to the upload endpoint.</summary>
    public const string PolicyName = "profile-upload";

    /// <summary>The error code returned with 429.</summary>
    public const string ErrorCode = "too_many_uploads";

    /// <summary>Registers the policy. Time comes from DI's <see cref="TimeProvider"/>, so tests can move a fake clock.</summary>
    public static IServiceCollection AddProfileUploadRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(PolicyName, context =>
            {
                // The policy runs after authorization, so only the profile's owner reaches it. Partition by the
                // validated token subject; the route ID is never used as the key.
                var key = ProfileSecurity.TryGetUserId(context.User, out var userId) ? userId.ToString("D") : "unidentified";
                var clock = context.RequestServices.GetRequiredService<TimeProvider>();
                return RateLimitPartition.Get(key, _ =>
                    new SlidingLogRateLimiter(ProfileImageRules.MaxUploadsPerWindow, ProfileImageRules.UploadWindow, clock));
            });
            options.OnRejected = async (context, ct) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    var seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
                    context.HttpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
                }
                await context.HttpContext.Response.WriteAsJsonAsync(
                    new ApiErrorResponse(429, "Too many uploads. Wait a while before trying again.", ErrorCode), ct);
            };
        });
        return services;
    }
}

/// <summary>
/// A sliding-window-log limiter: at most <c>permitLimit</c> acquisitions in any <c>window</c>-long span, measured with
/// an injectable <see cref="TimeProvider"/>. Used one instance per user through a partitioned policy.
/// </summary>
public sealed class SlidingLogRateLimiter : RateLimiter
{
    private readonly int _permitLimit;
    private readonly TimeSpan _window;
    private readonly TimeProvider _clock;
    private readonly Queue<DateTimeOffset> _acquired = new();
    private readonly object _gate = new();
    private long _successful;
    private long _failed;
    private DateTimeOffset _lastActivity;

    /// <summary>Creates the limiter.</summary>
    public SlidingLogRateLimiter(int permitLimit, TimeSpan window, TimeProvider clock)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(permitLimit, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(window, TimeSpan.Zero);
        _permitLimit = permitLimit;
        _window = window;
        _clock = clock;
        _lastActivity = clock.GetUtcNow();
    }

    /// <inheritdoc />
    public override TimeSpan? IdleDuration
    {
        get
        {
            lock (_gate)
            {
                // One clock read, so expiry and idle time are measured at the same instant.
                var now = _clock.GetUtcNow();
                Expire(now);
                return _acquired.Count == 0 ? now - _lastActivity : null;
            }
        }
    }

    /// <inheritdoc />
    public override RateLimiterStatistics GetStatistics()
    {
        lock (_gate)
        {
            Expire(_clock.GetUtcNow());
            return new RateLimiterStatistics
            {
                CurrentAvailablePermits = _permitLimit - _acquired.Count,
                CurrentQueuedCount = 0,
                TotalSuccessfulLeases = _successful,
                TotalFailedLeases = _failed,
            };
        }
    }

    /// <inheritdoc />
    protected override RateLimitLease AttemptAcquireCore(int permitCount)
    {
        if (permitCount != 1) throw new ArgumentOutOfRangeException(nameof(permitCount), "Only single permits are supported.");
        lock (_gate)
        {
            // Read the clock inside the lock so concurrent requests enqueue timestamps in order; Expire and
            // Retry-After both rely on the queue being sorted oldest-first.
            var now = _clock.GetUtcNow();
            _lastActivity = now;
            Expire(now);
            if (_acquired.Count < _permitLimit)
            {
                _acquired.Enqueue(now);
                _successful++;
                return Lease.Granted;
            }
            _failed++;
            var retryAfter = _acquired.Peek() + _window - now;
            return new Lease(false, retryAfter > TimeSpan.Zero ? retryAfter : TimeSpan.Zero);
        }
    }

    /// <inheritdoc />
    protected override ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken cancellationToken)
    {
        // No queuing: a request over the limit is rejected immediately with Retry-After.
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(AttemptAcquireCore(permitCount));
    }

    private void Expire(DateTimeOffset now)
    {
        while (_acquired.Count > 0 && _acquired.Peek() + _window <= now) _acquired.Dequeue();
    }

    private sealed class Lease(bool acquired, TimeSpan? retryAfter) : RateLimitLease
    {
        public static readonly Lease Granted = new(true, null);

        public override bool IsAcquired => acquired;

        public override IEnumerable<string> MetadataNames =>
            retryAfter is null ? [] : [MetadataName.RetryAfter.Name];

        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            if (retryAfter is { } value && metadataName == MetadataName.RetryAfter.Name)
            {
                metadata = value;
                return true;
            }
            metadata = null;
            return false;
        }
    }
}
