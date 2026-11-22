using System.Buffers.Binary;

namespace Profile.Tests.Support;

/// <summary>Builds small, structurally valid PNG and JPEG files, optionally padded to an exact size.</summary>
public static class TestImages
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] PngIend = [0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82];

    /// <summary>Size of the smallest PNG this builder makes (no padding chunk).</summary>
    public const int MinPngSize = 8 + 25 + 12;

    /// <summary>A PNG with the given dimensions. <paramref name="totalSize"/> pads it with a tEXt chunk.</summary>
    public static byte[] Png(int width = 4, int height = 3, int? totalSize = null)
    {
        var bytes = new List<byte>(PngSignature);
        var ihdr = new byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(ihdr.AsSpan(0, 4), (uint)width);
        BinaryPrimitives.WriteUInt32BigEndian(ihdr.AsSpan(4, 4), (uint)height);
        ihdr[8] = 8; // bit depth
        ihdr[9] = 2; // truecolour
        AddChunk(bytes, "IHDR", ihdr);

        if (totalSize is { } size)
        {
            var padding = size - MinPngSize - 12;
            if (padding < 0) throw new ArgumentOutOfRangeException(nameof(totalSize));
            AddChunk(bytes, "tEXt", new byte[padding]);
        }
        bytes.AddRange(PngIend);
        return [.. bytes];
    }

    /// <summary>Size of the smallest JPEG this builder makes (one byte of scan data).</summary>
    public const int MinJpegSize = 2 + 18 + 19 + 14 + 1 + 2;

    /// <summary>A baseline JPEG header with the given dimensions. <paramref name="totalSize"/> pads the scan data.</summary>
    public static byte[] Jpeg(int width = 4, int height = 3, int? totalSize = null)
    {
        var bytes = new List<byte> { 0xFF, 0xD8 };
        bytes.AddRange([0xFF, 0xE0, 0x00, 0x10, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0x00, 0x01, 0x01, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00]);
        bytes.AddRange([0xFF, 0xC0, 0x00, 0x11, 0x08, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width,
            0x03, 0x01, 0x22, 0x00, 0x02, 0x11, 0x01, 0x03, 0x11, 0x01]);
        bytes.AddRange([0xFF, 0xDA, 0x00, 0x0C, 0x03, 0x01, 0x00, 0x02, 0x11, 0x03, 0x11, 0x00, 0x3F, 0x00]);

        var scan = totalSize is { } size ? size - MinJpegSize + 1 : 1;
        if (scan < 1) throw new ArgumentOutOfRangeException(nameof(totalSize));
        bytes.AddRange(Enumerable.Repeat((byte)0x2A, scan));
        bytes.AddRange([0xFF, 0xD9]);
        return [.. bytes];
    }

    /// <summary>The first bytes of a GIF, for unsupported-format tests.</summary>
    public static byte[] Gif() => "GIF89a\x01\x00\x01\x00\x00\x00\x00;"u8.ToArray();

    private static void AddChunk(List<byte> bytes, string type, byte[] data)
    {
        var length = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(length, (uint)data.Length);
        bytes.AddRange(length);
        bytes.AddRange(type.Select(c => (byte)c));
        bytes.AddRange(data);
        bytes.AddRange(new byte[4]); // CRC (not checked by the validator)
    }
}
