using System.Collections.Concurrent;
using Profile.Domain.Entities;

namespace Profile.Data.Repositories;

/// <summary>
/// In-memory repository for local development and tests. Stores snapshots, so changing a returned
/// profile has no effect until <see cref="SaveAsync"/> succeeds. Never a fallback for database failures.
/// </summary>
public sealed class InMemoryProfileRepository : IProfileRepository
{
    private sealed record Snapshot(Guid UserId, string? ObjectKey, string? ContentType, int? SizeBytes, DateTimeOffset UpdatedAt);

    private readonly ConcurrentDictionary<Guid, Snapshot> _profiles = new();

    /// <inheritdoc />
    public Task<UserProfile?> GetAsync(Guid userId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_profiles.TryGetValue(userId, out var s)
            ? UserProfile.Restore(s.UserId, s.ObjectKey, s.ContentType, s.SizeBytes, s.UpdatedAt)
            : null);
    }

    /// <inheritdoc />
    public Task SaveAsync(UserProfile profile, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(profile);
        _profiles[profile.UserId] = new Snapshot(profile.UserId, profile.PictureObjectKey,
            profile.PictureContentType, profile.PictureSizeBytes, profile.UpdatedAt);
        return Task.CompletedTask;
    }
}
