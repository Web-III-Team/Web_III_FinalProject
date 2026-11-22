namespace Profile.Data.Storage;

/// <summary>Private object storage for profile pictures. Only the Profile API talks to it.</summary>
public interface IProfileImageStore
{
    /// <summary>Stores a new object. Never overwrites an existing key.</summary>
    /// <exception cref="ProfileStorageUnavailableException">Storage can't be reached or rejected the upload.</exception>
    Task UploadAsync(string objectKey, ReadOnlyMemory<byte> content, string contentType, CancellationToken ct);

    /// <summary>Returns the object's bytes, or <c>null</c> when it doesn't exist.</summary>
    /// <exception cref="ProfileStorageUnavailableException">Storage can't be reached.</exception>
    Task<byte[]?> ReadAsync(string objectKey, CancellationToken ct);

    /// <summary>Deletes the object. Deleting a missing object succeeds.</summary>
    /// <exception cref="ProfileStorageUnavailableException">Storage can't be reached.</exception>
    Task DeleteAsync(string objectKey, CancellationToken ct);
}

/// <summary>Image storage is unreachable, misconfigured, or rejected a request. The message never contains URLs, keys, or bucket names.</summary>
public sealed class ProfileStorageUnavailableException(string message, Exception? inner = null)
    : Exception(message, inner);
