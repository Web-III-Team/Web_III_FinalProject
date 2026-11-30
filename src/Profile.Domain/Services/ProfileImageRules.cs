namespace Profile.Domain.Services;

/// <summary>Documented limits for profile pictures.</summary>
public static class ProfileImageRules
{
    /// <summary>Largest accepted file: 2 MB (2,097,152 bytes), inclusive.</summary>
    public const int MaxBytes = 2 * 1024 * 1024;
}
