using System.Buffers.Binary;
using Profile.Domain.Exceptions;
using Profile.Domain.Images;

namespace Profile.Domain.Services;

/// <summary>
/// Validates an uploaded profile picture. The declared content type, the file's magic bytes, and the
/// image header must all agree. The file name and extension are never used.
/// </summary>
public static class ProfileImageValidator
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] PngIend = [0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82];

    /// <summary>Checks the file and returns its confirmed format and dimensions.</summary>
    /// <exception cref="InvalidImageException">Empty, mismatched, truncated, or malformed file.</exception>
    /// <exception cref="ImageTooLargeException">Larger than <see cref="ProfileImageRules.MaxBytes"/>.</exception>
    /// <exception cref="UnsupportedImageFormatException">Declared type is not JPEG or PNG.</exception>
    public static ValidatedImage Validate(string? declaredContentType, ReadOnlySpan<byte> content)
    {
        if (content.IsEmpty) throw new InvalidImageException("the file is empty");
        if (content.Length > ProfileImageRules.MaxBytes) throw new ImageTooLargeException(ProfileImageRules.MaxBytes);
        if (!ImageFormats.TryParseContentType(declaredContentType, out var declared)) throw new UnsupportedImageFormatException();

        var (width, height) = declared switch
        {
            ImageFormat.Png => ReadPng(content),
            ImageFormat.Jpeg => ReadJpeg(content),
            _ => throw new UnsupportedImageFormatException(),
        };
        if (width > ProfileImageRules.MaxDimension || height > ProfileImageRules.MaxDimension)
            throw new InvalidImageException($"image dimensions exceed {ProfileImageRules.MaxDimension} x {ProfileImageRules.MaxDimension} pixels");
        return new ValidatedImage(declared, width, height, content.Length);
    }

    private static (int Width, int Height) ReadPng(ReadOnlySpan<byte> data)
    {
        if (!data.StartsWith(PngSignature)) throw new InvalidImageException("content does not match image/png");
        // Signature (8) + IHDR length/type (8) + IHDR data (13) + CRC (4) + IEND chunk (12).
        if (data.Length < 8 + 8 + 13 + 4 + 12) throw new InvalidImageException("PNG is truncated");

        var ihdrLength = BinaryPrimitives.ReadUInt32BigEndian(data[8..12]);
        if (ihdrLength != 13 || !data[12..16].SequenceEqual("IHDR"u8)) throw new InvalidImageException("PNG header is missing");

        var width = BinaryPrimitives.ReadUInt32BigEndian(data[16..20]);
        var height = BinaryPrimitives.ReadUInt32BigEndian(data[20..24]);
        if (width == 0 || height == 0 || width > int.MaxValue || height > int.MaxValue)
            throw new InvalidImageException("PNG dimensions are invalid");

        var bitDepth = data[24];
        var colorType = data[25];
        if (bitDepth is not (1 or 2 or 4 or 8 or 16) || colorType is not (0 or 2 or 3 or 4 or 6))
            throw new InvalidImageException("PNG header is invalid");

        if (!data[^PngIend.Length..].SequenceEqual(PngIend)) throw new InvalidImageException("PNG is truncated");
        return ((int)width, (int)height);
    }

    private static (int Width, int Height) ReadJpeg(ReadOnlySpan<byte> data)
    {
        if (data.Length < 4 || data[0] != 0xFF || data[1] != 0xD8 || data[2] != 0xFF)
            throw new InvalidImageException("content does not match image/jpeg");
        if (data[^2] != 0xFF || data[^1] != 0xD9) throw new InvalidImageException("JPEG is truncated");

        var offset = 2;
        while (offset < data.Length - 1)
        {
            if (data[offset] != 0xFF) throw new InvalidImageException("JPEG segment is malformed");
            var marker = data[offset + 1];
            if (marker == 0xFF) { offset++; continue; }          // fill byte
            offset += 2;

            if (marker is 0x01 or (>= 0xD0 and <= 0xD7)) continue; // standalone markers carry no length
            if (marker is 0xD9 or 0xDA) break;                     // end of image or start of scan before a frame header

            if (offset + 2 > data.Length) throw new InvalidImageException("JPEG segment is truncated");
            var length = BinaryPrimitives.ReadUInt16BigEndian(data[offset..(offset + 2)]);
            if (length < 2 || offset + length > data.Length) throw new InvalidImageException("JPEG segment is truncated");

            if (IsStartOfFrame(marker))
            {
                if (length < 8) throw new InvalidImageException("JPEG frame header is invalid");
                var height = BinaryPrimitives.ReadUInt16BigEndian(data[(offset + 3)..(offset + 5)]);
                var width = BinaryPrimitives.ReadUInt16BigEndian(data[(offset + 5)..(offset + 7)]);
                if (width == 0 || height == 0) throw new InvalidImageException("JPEG dimensions are invalid");
                return (width, height);
            }
            offset += length;
        }
        throw new InvalidImageException("JPEG frame header is missing");
    }

    // SOF0–SOF15, excluding DHT (C4), JPG (C8), and DAC (CC).
    private static bool IsStartOfFrame(byte marker) =>
        marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC;
}
