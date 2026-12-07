using Profile.Domain.Exceptions;
using Profile.Domain.Images;
using Profile.Domain.Services;
using Profile.Tests.Support;

namespace Profile.UnitTests.Domain;

public sealed class ProfileImageValidatorTests
{
    [Fact]
    public void Validate_ValidPng_ReturnsFormatAndDimensions()
    {
        var png = TestImages.Png(width: 64, height: 32);

        var image = ProfileImageValidator.Validate("image/png", png);

        Assert.Equal(ImageFormat.Png, image.Format);
        Assert.Equal(64, image.Width);
        Assert.Equal(32, image.Height);
        Assert.Equal(png.Length, image.SizeBytes);
    }

    [Fact]
    public void Validate_ValidJpeg_ReturnsFormatAndDimensions()
    {
        var jpeg = TestImages.Jpeg(width: 640, height: 480);

        var image = ProfileImageValidator.Validate("image/jpeg", jpeg);

        Assert.Equal(ImageFormat.Jpeg, image.Format);
        Assert.Equal(640, image.Width);
        Assert.Equal(480, image.Height);
    }

    [Theory]
    [InlineData("IMAGE/PNG")]
    [InlineData("image/png; charset=binary")]
    [InlineData(" image/png ")]
    public void Validate_DeclaredTypeVariants_AreAccepted(string declared)
    {
        var image = ProfileImageValidator.Validate(declared, TestImages.Png());
        Assert.Equal(ImageFormat.Png, image.Format);
    }

    [Fact]
    public void Validate_ExactlyMaxSize_IsAccepted()
    {
        var png = TestImages.Png(totalSize: ProfileImageRules.MaxBytes);
        Assert.Equal(ProfileImageRules.MaxBytes, png.Length);

        var image = ProfileImageValidator.Validate("image/png", png);

        Assert.Equal(ProfileImageRules.MaxBytes, image.SizeBytes);
    }

    [Fact]
    public void Validate_OneByteOverMax_ThrowsImageTooLarge()
    {
        var png = TestImages.Png(totalSize: ProfileImageRules.MaxBytes + 1);
        Assert.Throws<ImageTooLargeException>(() => ProfileImageValidator.Validate("image/png", png));
    }

    [Fact]
    public void Validate_EmptyFile_ThrowsInvalidImage()
    {
        Assert.Throws<InvalidImageException>(() => ProfileImageValidator.Validate("image/png", ReadOnlySpan<byte>.Empty));
    }

    [Theory]
    [InlineData("image/gif")]
    [InlineData("image/webp")]
    [InlineData("image/svg+xml")]
    [InlineData("image/jpg")]
    [InlineData("application/octet-stream")]
    [InlineData("")]
    [InlineData(null)]
    public void Validate_UnsupportedDeclaredType_ThrowsUnsupportedFormat(string? declared)
    {
        Assert.Throws<UnsupportedImageFormatException>(() => ProfileImageValidator.Validate(declared, TestImages.Png()));
    }

    [Fact]
    public void Validate_GifBytesDeclaredAsPng_ThrowsInvalidImage()
    {
        Assert.Throws<InvalidImageException>(() => ProfileImageValidator.Validate("image/png", TestImages.Gif()));
    }

    [Fact]
    public void Validate_JpegBytesDeclaredAsPng_ThrowsInvalidImage()
    {
        Assert.Throws<InvalidImageException>(() => ProfileImageValidator.Validate("image/png", TestImages.Jpeg()));
    }

    [Fact]
    public void Validate_PngBytesDeclaredAsJpeg_ThrowsInvalidImage()
    {
        Assert.Throws<InvalidImageException>(() => ProfileImageValidator.Validate("image/jpeg", TestImages.Png()));
    }

    [Fact]
    public void Validate_TextDeclaredAsJpeg_ThrowsInvalidImage()
    {
        Assert.Throws<InvalidImageException>(() => ProfileImageValidator.Validate("image/jpeg", "<script>alert(1)</script>"u8.ToArray()));
    }

    [Fact]
    public void Validate_TruncatedPng_ThrowsInvalidImage()
    {
        var png = TestImages.Png();
        Assert.Throws<InvalidImageException>(() => ProfileImageValidator.Validate("image/png", png[..^12]));
    }

    [Fact]
    public void Validate_PngSignatureOnly_ThrowsInvalidImage()
    {
        Assert.Throws<InvalidImageException>(() => ProfileImageValidator.Validate("image/png", TestImages.Png()[..8]));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, 0)]
    public void Validate_PngZeroDimension_ThrowsInvalidImage(int width, int height)
    {
        Assert.Throws<InvalidImageException>(() => ProfileImageValidator.Validate("image/png", TestImages.Png(width, height)));
    }

    [Fact]
    public void Validate_PngWithBadBitDepth_ThrowsInvalidImage()
    {
        var png = TestImages.Png();
        png[24] = 7;
        Assert.Throws<InvalidImageException>(() => ProfileImageValidator.Validate("image/png", png));
    }

    [Fact]
    public void Validate_TruncatedJpeg_ThrowsInvalidImage()
    {
        var jpeg = TestImages.Jpeg();
        Assert.Throws<InvalidImageException>(() => ProfileImageValidator.Validate("image/jpeg", jpeg[..^2]));
    }

    [Fact]
    public void Validate_JpegWithoutFrameHeader_ThrowsInvalidImage()
    {
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 0xDA, 0x00, 0x02, 0x2A, 0xFF, 0xD9];
        Assert.Throws<InvalidImageException>(() => ProfileImageValidator.Validate("image/jpeg", jpeg));
    }

    [Fact]
    public void Validate_JpegZeroWidth_ThrowsInvalidImage()
    {
        Assert.Throws<InvalidImageException>(() => ProfileImageValidator.Validate("image/jpeg", TestImages.Jpeg(width: 0)));
    }

    [Fact]
    public void Validate_JpegSegmentLengthPastEnd_ThrowsInvalidImage()
    {
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x7F, 0xFF, 0x00, 0x00, 0xFF, 0xD9];
        Assert.Throws<InvalidImageException>(() => ProfileImageValidator.Validate("image/jpeg", jpeg));
    }

    [Fact]
    public void Validate_OversizedWrongType_ReportsSizeFirst()
    {
        var big = new byte[ProfileImageRules.MaxBytes + 1];
        Assert.Throws<ImageTooLargeException>(() => ProfileImageValidator.Validate("image/gif", big));
    }

    [Theory]
    [InlineData("image/png")]
    [InlineData("image/jpeg")]
    public void Validate_ExactlyMaximumDimensions_AcceptsBothFormats(string contentType)
    {
        var limit = ProfileImageRules.MaxDimension;
        var bytes = contentType == "image/png" ? TestImages.Png(limit, limit) : TestImages.Jpeg(limit, limit);
        var image = ProfileImageValidator.Validate(contentType, bytes);
        Assert.Equal(limit, image.Width);
        Assert.Equal(limit, image.Height);
    }

    [Theory]
    [InlineData("image/png", true)]
    [InlineData("image/png", false)]
    [InlineData("image/jpeg", true)]
    [InlineData("image/jpeg", false)]
    public void Validate_OneDimensionOverMaximum_RejectsBothFormats(string contentType, bool overWidth)
    {
        var width = overWidth ? ProfileImageRules.MaxDimension + 1 : 1;
        var height = overWidth ? 1 : ProfileImageRules.MaxDimension + 1;
        var bytes = contentType == "image/png" ? TestImages.Png(width, height) : TestImages.Jpeg(width, height);
        Assert.True(bytes.Length < ProfileImageRules.MaxBytes);
        Assert.Throws<InvalidImageException>(() => ProfileImageValidator.Validate(contentType, bytes));
    }
}
