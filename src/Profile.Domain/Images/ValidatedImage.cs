namespace Profile.Domain.Images;

/// <summary>An image that passed every profile-picture rule.</summary>
/// <param name="Format">The format confirmed by both the declared type and the file's bytes.</param>
/// <param name="Width">Pixel width read from the image header.</param>
/// <param name="Height">Pixel height read from the image header.</param>
/// <param name="SizeBytes">File size in bytes.</param>
public sealed record ValidatedImage(ImageFormat Format, int Width, int Height, int SizeBytes);
