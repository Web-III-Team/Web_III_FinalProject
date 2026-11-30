namespace Profile.Domain.Exceptions;

/// <summary>Base type for an uploaded file that breaks a profile-picture rule.</summary>
public abstract class ProfileImageException(string message) : Exception(message);

/// <summary>The declared content type is missing or is not JPEG or PNG.</summary>
public sealed class UnsupportedImageFormatException()
    : ProfileImageException("Only JPEG and PNG images are allowed.");

/// <summary>The file is larger than the size limit.</summary>
public sealed class ImageTooLargeException(int maxBytes)
    : ProfileImageException($"Image is larger than {maxBytes / (1024 * 1024)} MB.");

/// <summary>The file is empty, doesn't match its declared type, or isn't a well-formed image.</summary>
public sealed class InvalidImageException(string reason)
    : ProfileImageException($"The file is not a valid image: {reason}.");

/// <summary>A profile was created or changed with an invalid value.</summary>
public sealed class InvalidProfileException(string message) : Exception(message);
