using Profile.Domain.Exceptions;
using Profile.Domain.Images;
using Profile.Domain.Services;

namespace Profile.Domain.Entities;

/// <summary>A user's shared profile. Identified by the identity provider's user ID (the token <c>sub</c>).</summary>
public sealed class UserProfile
{
    /// <summary>The identity provider's user ID.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Storage key of the current picture, or <c>null</c> when none is set.</summary>
    public string? PictureObjectKey { get; private set; }

    /// <summary>Media type of the current picture.</summary>
    public string? PictureContentType { get; private set; }

    /// <summary>Size of the current picture in bytes.</summary>
    public int? PictureSizeBytes { get; private set; }

    /// <summary>When the profile last changed (UTC).</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Whether a picture is set.</summary>
    public bool HasPicture => PictureObjectKey is not null;

    private UserProfile() { }

    /// <summary>Creates an empty profile for a user.</summary>
    public UserProfile(Guid userId, DateTimeOffset now)
    {
        if (userId == Guid.Empty) throw new InvalidProfileException("User ID is required.");
        UserId = userId;
        UpdatedAt = now.ToUniversalTime();
    }

    /// <summary>Rebuilds a profile from stored values (used by repositories).</summary>
    public static UserProfile Restore(Guid userId, string? objectKey, string? contentType, int? sizeBytes, DateTimeOffset updatedAt)
    {
        var profile = new UserProfile(userId, updatedAt);
        if (objectKey is not null)
        {
            if (!ImageFormats.TryParseContentType(contentType, out _) || sizeBytes is null or <= 0 or > ProfileImageRules.MaxBytes)
                throw new InvalidProfileException("Stored picture values are inconsistent.");
            profile.PictureObjectKey = objectKey;
            profile.PictureContentType = contentType;
            profile.PictureSizeBytes = sizeBytes;
        }
        return profile;
    }

    /// <summary>Points the profile at a newly stored, validated picture.</summary>
    public void SetPicture(string objectKey, ValidatedImage image, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(objectKey)) throw new InvalidProfileException("Object key is required.");
        ArgumentNullException.ThrowIfNull(image);
        PictureObjectKey = objectKey;
        PictureContentType = image.Format.ContentType();
        PictureSizeBytes = image.SizeBytes;
        UpdatedAt = now.ToUniversalTime();
    }
}
