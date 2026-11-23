using System.Collections.Concurrent;

namespace Profile.Data.Storage;

/// <summary>In-memory image store for local development and tests. Each operation can be told to fail.</summary>
public sealed class InMemoryProfileImageStore : IProfileImageStore
{
    private readonly ConcurrentDictionary<string, byte[]> _objects = new(StringComparer.Ordinal);

    /// <summary>When true, <see cref="UploadAsync"/> throws <see cref="ProfileStorageUnavailableException"/>.</summary>
    public bool FailUploads { get; set; }

    /// <summary>When true, <see cref="ReadAsync"/> throws <see cref="ProfileStorageUnavailableException"/>.</summary>
    public bool FailReads { get; set; }

    /// <summary>When true, <see cref="DeleteAsync"/> throws <see cref="ProfileStorageUnavailableException"/>.</summary>
    public bool FailDeletes { get; set; }

    /// <summary>Keys currently stored.</summary>
    public IReadOnlyCollection<string> Keys => _objects.Keys.ToArray();

    /// <inheritdoc />
    public Task UploadAsync(string objectKey, ReadOnlyMemory<byte> content, string contentType, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (FailUploads) throw new ProfileStorageUnavailableException("Profile image storage is unavailable.");
        if (!_objects.TryAdd(objectKey, content.ToArray()))
            throw new ProfileStorageUnavailableException("Profile image storage rejected the upload.");
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<byte[]?> ReadAsync(string objectKey, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (FailReads) throw new ProfileStorageUnavailableException("Profile image storage is unavailable.");
        return Task.FromResult(_objects.TryGetValue(objectKey, out var bytes) ? bytes.ToArray() : null);
    }

    /// <inheritdoc />
    public Task DeleteAsync(string objectKey, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (FailDeletes) throw new ProfileStorageUnavailableException("Profile image storage is unavailable.");
        _objects.TryRemove(objectKey, out _);
        return Task.CompletedTask;
    }
}
