using Profile.Api.Contracts;
using Profile.Data.Repositories;
using Profile.Data.Storage;
using Profile.Domain.Entities;
using Profile.Domain.Exceptions;
using Profile.Domain.Images;
using Profile.Domain.Services;

namespace Profile.Api.Application;

/// <summary>An error the endpoints return as an <see cref="ApiErrorResponse"/>.</summary>
public sealed record ProfileError(int Status, string Title, string Code)
{
    /// <summary>The response body for this error.</summary>
    public ApiErrorResponse ToResponse() => new(Status, Title, Code);

    internal static readonly ProfileError ProfileNotFound = new(404, "Profile not found.", "profile_not_found");
    internal static readonly ProfileError PictureNotFound = new(404, "Profile picture not found.", "picture_not_found");
    internal static readonly ProfileError Unavailable = new(503, "Profile storage is temporarily unavailable.", "storage_unavailable");
}

/// <summary>Either a value or an error.</summary>
public sealed record ProfileResult<T>(T? Value, ProfileError? Error)
{
    internal static ProfileResult<T> Ok(T value) => new(value, null);
    internal static ProfileResult<T> Fail(ProfileError error) => new(default, error);
}

/// <summary>A stored picture ready to stream.</summary>
public sealed record ProfilePicture(byte[] Content, string ContentType);

/// <summary>
/// Profile use cases. Uploads run validate → upload new object → save profile → delete old object, so a failed
/// upload or save leaves the saved profile unchanged. Errors never include storage or database details.
/// </summary>
public sealed class ProfileService(
    IProfileRepository repository,
    IProfileImageStore images,
    TimeProvider clock,
    ILogger<ProfileService> logger)
{
    /// <summary>Returns the user's profile.</summary>
    public async Task<ProfileResult<ProfileResponse>> GetAsync(Guid userId, CancellationToken ct)
    {
        try
        {
            var profile = await repository.GetAsync(userId, ct);
            return profile is null
                ? ProfileResult<ProfileResponse>.Fail(ProfileError.ProfileNotFound)
                : ProfileResult<ProfileResponse>.Ok(ToResponse(profile));
        }
        catch (ProfileRepositoryUnavailableException e) { return Unavailable<ProfileResponse>(e, "read profile"); }
    }

    /// <summary>Returns the user's current picture bytes.</summary>
    public async Task<ProfileResult<ProfilePicture>> GetPictureAsync(Guid userId, CancellationToken ct)
    {
        try
        {
            var profile = await repository.GetAsync(userId, ct);
            if (profile is not { HasPicture: true }) return ProfileResult<ProfilePicture>.Fail(ProfileError.PictureNotFound);

            var bytes = await images.ReadAsync(profile.PictureObjectKey!, ct);
            if (bytes is null)
            {
                logger.LogWarning("Profile {UserId} points to a picture that is missing from storage.", userId);
                return ProfileResult<ProfilePicture>.Fail(ProfileError.PictureNotFound);
            }
            return ProfileResult<ProfilePicture>.Ok(new ProfilePicture(bytes, profile.PictureContentType!));
        }
        catch (ProfileRepositoryUnavailableException e) { return Unavailable<ProfilePicture>(e, "read profile"); }
        catch (ProfileStorageUnavailableException e) { return Unavailable<ProfilePicture>(e, "read picture"); }
    }

    /// <summary>Validates and stores a new picture, then points the profile at it.</summary>
    public async Task<ProfileResult<ProfileResponse>> SetPictureAsync(
        Guid userId, string? declaredContentType, byte[] content, CancellationToken ct)
    {
        ValidatedImage image;
        try { image = ProfileImageValidator.Validate(declaredContentType, content); }
        catch (ProfileImageException e) { return ProfileResult<ProfileResponse>.Fail(ToError(e)); }

        UserProfile? existing;
        try { existing = await repository.GetAsync(userId, ct); }
        catch (ProfileRepositoryUnavailableException e) { return Unavailable<ProfileResponse>(e, "read profile"); }

        var newKey = $"{userId:D}/{Guid.NewGuid():N}.{image.Format.Extension()}";
        try { await images.UploadAsync(newKey, content, image.Format.ContentType(), ct); }
        catch (ProfileStorageUnavailableException e) { return Unavailable<ProfileResponse>(e, "upload picture"); }

        var now = clock.GetUtcNow();
        var oldKey = existing?.PictureObjectKey;
        var profile = existing ?? new UserProfile(userId, now);
        profile.SetPicture(newKey, image, now);

        try { await repository.SaveAsync(profile, ct); }
        catch (ProfileRepositoryUnavailableException e)
        {
            await TryDeleteAsync(newKey, "remove the uploaded picture after a failed save");
            return Unavailable<ProfileResponse>(e, "save profile");
        }

        if (oldKey is not null) await TryDeleteAsync(oldKey, "remove the previous picture");
        return ProfileResult<ProfileResponse>.Ok(ToResponse(profile));
    }

    private async Task TryDeleteAsync(string objectKey, string purpose)
    {
        try { await images.DeleteAsync(objectKey, CancellationToken.None); }
        catch (ProfileStorageUnavailableException e)
        {
            // Best effort: the profile is already consistent. Log only our own exception type and message.
            logger.LogWarning("Could not {Purpose}: {Error}", purpose, e.Message);
        }
    }

    private ProfileResult<T> Unavailable<T>(Exception e, string operation)
    {
        logger.LogError("Profile dependency failed during {Operation}: {ErrorType}: {Error}", operation, e.GetType().Name, e.Message);
        return ProfileResult<T>.Fail(ProfileError.Unavailable);
    }

    private static ProfileError ToError(ProfileImageException e) => e switch
    {
        ImageTooLargeException => new ProfileError(413, e.Message, "file_too_large"),
        UnsupportedImageFormatException => new ProfileError(400, e.Message, "unsupported_format"),
        _ => new ProfileError(400, e.Message, "invalid_image"),
    };

    private static ProfileResponse ToResponse(UserProfile p) => new(
        p.UserId,
        p.HasPicture,
        p.HasPicture ? $"/profiles/{p.UserId:D}/picture" : null,
        p.PictureContentType,
        p.UpdatedAt);
}
