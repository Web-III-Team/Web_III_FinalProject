namespace Profile.Domain.Services;

/// <summary>Documented limits for profile pictures.</summary>
public static class ProfileImageRules
{
    /// <summary>Largest accepted file: 2 MB (2,097,152 bytes), inclusive.</summary>
    public const int MaxBytes = 2 * 1024 * 1024;

    /// <summary>Largest accepted declared width or height, inclusive (at most 4,194,304 pixels).</summary>
    public const int MaxDimension = 2048;

    /// <summary>
    /// Upload attempts each signed-in user may make within <see cref="UploadWindow"/> (sliding). Every attempt that
    /// passes sign-in and ownership counts, including files that are then rejected, so invalid files can't be used
    /// to flood the service. Reading a picture is not limited.
    /// </summary>
    /// <remarks>
    /// The count is kept in each API instance's memory. With N replicas a user could make up to N × the limit per
    /// window, and a restart resets the count. Acceptable for this deployment; a shared store would be needed to make
    /// it exact across instances.
    /// </remarks>
    public const int MaxUploadsPerWindow = 10;

    /// <summary>Length of the sliding upload window: 1 hour.</summary>
    public static readonly TimeSpan UploadWindow = TimeSpan.FromHours(1);
}
