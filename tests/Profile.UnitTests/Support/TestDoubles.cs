using Profile.Data.Repositories;
using Profile.Domain.Entities;

namespace Profile.Tests.Support;

/// <summary>Wraps a repository so reads or saves can be made to fail like an unreachable database.</summary>
public sealed class ToggleableProfileRepository(IProfileRepository inner) : IProfileRepository
{
    /// <summary>When true, reads throw <see cref="ProfileRepositoryUnavailableException"/>.</summary>
    public bool FailReads { get; set; }

    /// <summary>When true, saves throw <see cref="ProfileRepositoryUnavailableException"/>.</summary>
    public bool FailSaves { get; set; }

    /// <inheritdoc />
    public Task<UserProfile?> GetAsync(Guid userId, CancellationToken ct) => FailReads
        ? throw new ProfileRepositoryUnavailableException("Profile storage is unavailable.")
        : inner.GetAsync(userId, ct);

    /// <inheritdoc />
    public Task SaveAsync(UserProfile profile, CancellationToken ct) => FailSaves
        ? throw new ProfileRepositoryUnavailableException("Profile storage is unavailable.")
        : inner.SaveAsync(profile, ct);
}

/// <summary>A clock that returns a fixed, advanceable time.</summary>
public sealed class FixedTimeProvider(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => _now;

    /// <summary>Moves the clock forward.</summary>
    public void Advance(TimeSpan by) => _now += by;
}
