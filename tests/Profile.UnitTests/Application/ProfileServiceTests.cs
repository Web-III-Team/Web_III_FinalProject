using Microsoft.Extensions.Logging.Abstractions;
using Profile.Api.Application;
using Profile.Data.Repositories;
using Profile.Data.Storage;
using Profile.Tests.Support;

namespace Profile.UnitTests.Application;

public sealed class ProfileServiceTests
{
    private readonly InMemoryProfileImageStore _store = new();
    private readonly ToggleableProfileRepository _repository = new(new InMemoryProfileRepository());
    private readonly FixedTimeProvider _clock = new(new DateTimeOffset(2026, 11, 22, 18, 0, 0, TimeSpan.Zero));
    private readonly ProfileService _service;
    private readonly Guid _user = Guid.NewGuid();

    public ProfileServiceTests() =>
        _service = new ProfileService(_repository, _store, _clock, NullLogger<ProfileService>.Instance);

    [Fact]
    public async Task SetPictureAsync_FirstUpload_CreatesProfileAndStoresObject()
    {
        var png = TestImages.Png();

        var result = await _service.SetPictureAsync(_user, "image/png", png, CancellationToken.None);

        Assert.Null(result.Error);
        Assert.True(result.Value!.HasPicture);
        Assert.Equal($"/profiles/{_user:D}/picture", result.Value.PictureUrl);
        Assert.Equal("image/png", result.Value.PictureContentType);
        var key = Assert.Single(_store.Keys);
        Assert.StartsWith($"{_user:D}/", key);
        Assert.EndsWith(".png", key);
        Assert.Equal(png, await _store.ReadAsync(key, CancellationToken.None));
    }

    [Fact]
    public async Task SetPictureAsync_SecondUpload_ReplacesAndDeletesOldObject()
    {
        await _service.SetPictureAsync(_user, "image/png", TestImages.Png(), CancellationToken.None);
        var oldKey = Assert.Single(_store.Keys);
        _clock.Advance(TimeSpan.FromMinutes(1));

        var result = await _service.SetPictureAsync(_user, "image/jpeg", TestImages.Jpeg(), CancellationToken.None);

        Assert.Null(result.Error);
        Assert.Equal("image/jpeg", result.Value!.PictureContentType);
        var newKey = Assert.Single(_store.Keys);
        Assert.NotEqual(oldKey, newKey);
        Assert.EndsWith(".jpg", newKey);
    }

    [Fact]
    public async Task SetPictureAsync_InvalidImage_DoesNotTouchStorageOrProfile()
    {
        var result = await _service.SetPictureAsync(_user, "image/png", TestImages.Gif(), CancellationToken.None);

        Assert.Equal(400, result.Error!.Status);
        Assert.Equal("invalid_image", result.Error.Code);
        Assert.Empty(_store.Keys);
        Assert.Null(await _repository.GetAsync(_user, CancellationToken.None));
    }

    [Theory]
    [InlineData("image/gif", 400, "unsupported_format")]
    [InlineData("image/png", 413, "file_too_large")]
    public async Task SetPictureAsync_RuleViolation_MapsToDocumentedError(string declared, int status, string code)
    {
        var content = code == "file_too_large" ? TestImages.Png(totalSize: 2 * 1024 * 1024 + 1) : TestImages.Png();

        var result = await _service.SetPictureAsync(_user, declared, content, CancellationToken.None);

        Assert.Equal(status, result.Error!.Status);
        Assert.Equal(code, result.Error.Code);
    }

    [Fact]
    public async Task SetPictureAsync_UploadFails_Returns503AndKeepsExistingProfile()
    {
        await _service.SetPictureAsync(_user, "image/png", TestImages.Png(), CancellationToken.None);
        var before = (await _service.GetAsync(_user, CancellationToken.None)).Value!;
        var oldKey = Assert.Single(_store.Keys);
        _store.FailUploads = true;

        var result = await _service.SetPictureAsync(_user, "image/jpeg", TestImages.Jpeg(), CancellationToken.None);

        Assert.Equal(503, result.Error!.Status);
        Assert.Equal("storage_unavailable", result.Error.Code);
        Assert.Equal(before, (await _service.GetAsync(_user, CancellationToken.None)).Value);
        Assert.Equal(oldKey, Assert.Single(_store.Keys));
    }

    [Fact]
    public async Task SetPictureAsync_SaveFails_Returns503DeletesNewObjectAndKeepsProfile()
    {
        await _service.SetPictureAsync(_user, "image/png", TestImages.Png(), CancellationToken.None);
        var before = (await _service.GetAsync(_user, CancellationToken.None)).Value!;
        var oldKey = Assert.Single(_store.Keys);
        _repository.FailSaves = true;

        var result = await _service.SetPictureAsync(_user, "image/jpeg", TestImages.Jpeg(), CancellationToken.None);

        Assert.Equal(503, result.Error!.Status);
        _repository.FailSaves = false;
        Assert.Equal(before, (await _service.GetAsync(_user, CancellationToken.None)).Value);
        Assert.Equal(oldKey, Assert.Single(_store.Keys));
    }

    [Fact]
    public async Task SetPictureAsync_OldObjectDeleteFails_StillSucceeds()
    {
        await _service.SetPictureAsync(_user, "image/png", TestImages.Png(), CancellationToken.None);
        _store.FailDeletes = true;

        var result = await _service.SetPictureAsync(_user, "image/jpeg", TestImages.Jpeg(), CancellationToken.None);

        Assert.Null(result.Error);
        Assert.Equal("image/jpeg", result.Value!.PictureContentType);
    }

    [Fact]
    public async Task SetPictureAsync_RepositoryReadFails_Returns503WithoutUploading()
    {
        _repository.FailReads = true;

        var result = await _service.SetPictureAsync(_user, "image/png", TestImages.Png(), CancellationToken.None);

        Assert.Equal(503, result.Error!.Status);
        Assert.Empty(_store.Keys);
    }

    [Fact]
    public async Task GetAsync_NoProfile_Returns404()
    {
        var result = await _service.GetAsync(_user, CancellationToken.None);
        Assert.Equal("profile_not_found", result.Error!.Code);
    }

    [Fact]
    public async Task GetPictureAsync_StoredPicture_ReturnsBytesAndType()
    {
        var png = TestImages.Png();
        await _service.SetPictureAsync(_user, "image/png", png, CancellationToken.None);

        var result = await _service.GetPictureAsync(_user, CancellationToken.None);

        Assert.Equal(png, result.Value!.Content);
        Assert.Equal("image/png", result.Value.ContentType);
    }

    [Fact]
    public async Task GetPictureAsync_StorageReadFails_Returns503()
    {
        await _service.SetPictureAsync(_user, "image/png", TestImages.Png(), CancellationToken.None);
        _store.FailReads = true;

        var result = await _service.GetPictureAsync(_user, CancellationToken.None);

        Assert.Equal(503, result.Error!.Status);
    }

    [Fact]
    public async Task GetPictureAsync_NoPicture_Returns404()
    {
        var result = await _service.GetPictureAsync(_user, CancellationToken.None);
        Assert.Equal("picture_not_found", result.Error!.Code);
    }
}
