using Profile.Data.Repositories;
using Profile.Domain.Entities;
using Profile.Domain.Images;

namespace Profile.UnitTests.Repositories;

public sealed class InMemoryProfileRepositoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 22, 18, 0, 0, TimeSpan.Zero);
    private readonly InMemoryProfileRepository _repository = new();

    [Fact]
    public async Task GetAsync_Missing_ReturnsNull()
    {
        Assert.Null(await _repository.GetAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task SaveAsync_ThenGet_RoundTripsValues()
    {
        var profile = new UserProfile(Guid.NewGuid(), Now);
        profile.SetPicture("k.png", new ValidatedImage(ImageFormat.Png, 1, 1, 99), Now);

        await _repository.SaveAsync(profile, CancellationToken.None);
        var loaded = await _repository.GetAsync(profile.UserId, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal("k.png", loaded.PictureObjectKey);
        Assert.Equal("image/png", loaded.PictureContentType);
        Assert.Equal(99, loaded.PictureSizeBytes);
    }

    [Fact]
    public async Task GetAsync_ChangingReturnedProfile_DoesNotChangeStoredProfile()
    {
        var profile = new UserProfile(Guid.NewGuid(), Now);
        await _repository.SaveAsync(profile, CancellationToken.None);

        var loaded = await _repository.GetAsync(profile.UserId, CancellationToken.None);
        loaded!.SetPicture("unsaved.png", new ValidatedImage(ImageFormat.Png, 1, 1, 1), Now);

        var again = await _repository.GetAsync(profile.UserId, CancellationToken.None);
        Assert.False(again!.HasPicture);
    }
}
