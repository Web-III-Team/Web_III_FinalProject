using Profile.Domain.Entities;
using Profile.Domain.Exceptions;
using Profile.Domain.Images;

namespace Profile.UnitTests.Domain;

public sealed class UserProfileTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 22, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_EmptyUserId_ThrowsInvalidProfile()
    {
        Assert.Throws<InvalidProfileException>(() => new UserProfile(Guid.Empty, Now));
    }

    [Fact]
    public void Constructor_NewProfile_HasNoPicture()
    {
        var profile = new UserProfile(Guid.NewGuid(), Now);

        Assert.False(profile.HasPicture);
        Assert.Null(profile.PictureObjectKey);
        Assert.Equal(Now, profile.UpdatedAt);
    }

    [Fact]
    public void SetPicture_ValidImage_StoresKeyTypeSizeAndTime()
    {
        var profile = new UserProfile(Guid.NewGuid(), Now);
        var later = Now.AddMinutes(5);

        profile.SetPicture("u/abc.png", new ValidatedImage(ImageFormat.Png, 4, 3, 1234), later);

        Assert.True(profile.HasPicture);
        Assert.Equal("u/abc.png", profile.PictureObjectKey);
        Assert.Equal("image/png", profile.PictureContentType);
        Assert.Equal(1234, profile.PictureSizeBytes);
        Assert.Equal(later, profile.UpdatedAt);
    }

    [Fact]
    public void SetPicture_BlankKey_ThrowsInvalidProfile()
    {
        var profile = new UserProfile(Guid.NewGuid(), Now);
        Assert.Throws<InvalidProfileException>(() =>
            profile.SetPicture(" ", new ValidatedImage(ImageFormat.Png, 1, 1, 1), Now));
    }

    [Fact]
    public void Restore_InconsistentPictureValues_ThrowsInvalidProfile()
    {
        Assert.Throws<InvalidProfileException>(() =>
            UserProfile.Restore(Guid.NewGuid(), "u/abc.gif", "image/gif", 10, Now));
    }
}
