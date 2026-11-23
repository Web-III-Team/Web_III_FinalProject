namespace Profile.Domain.Images;

/// <summary>Image formats accepted for profile pictures.</summary>
public enum ImageFormat
{
    /// <summary>JPEG (<c>image/jpeg</c>).</summary>
    Jpeg,

    /// <summary>PNG (<c>image/png</c>).</summary>
    Png,
}

/// <summary>Content-type and file-extension helpers for <see cref="ImageFormat"/>.</summary>
public static class ImageFormats
{
    /// <summary>The media type stored and served for the format.</summary>
    public static string ContentType(this ImageFormat format) => format switch
    {
        ImageFormat.Jpeg => "image/jpeg",
        ImageFormat.Png => "image/png",
        _ => throw new ArgumentOutOfRangeException(nameof(format)),
    };

    /// <summary>The object-key extension for the format.</summary>
    public static string Extension(this ImageFormat format) => format switch
    {
        ImageFormat.Jpeg => "jpg",
        ImageFormat.Png => "png",
        _ => throw new ArgumentOutOfRangeException(nameof(format)),
    };

    /// <summary>
    /// Parses a declared media type such as <c>image/png</c> or <c>IMAGE/PNG; q=1</c>.
    /// Only <c>image/jpeg</c> and <c>image/png</c> are recognised.
    /// </summary>
    public static bool TryParseContentType(string? declared, out ImageFormat format)
    {
        format = default;
        if (string.IsNullOrWhiteSpace(declared)) return false;
        var mediaType = declared.Split(';', 2)[0].Trim();
        if (mediaType.Equals("image/jpeg", StringComparison.OrdinalIgnoreCase)) { format = ImageFormat.Jpeg; return true; }
        if (mediaType.Equals("image/png", StringComparison.OrdinalIgnoreCase)) { format = ImageFormat.Png; return true; }
        return false;
    }
}
