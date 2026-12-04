using System.Net;
using System.Net.Http.Json;
using Profile.Api.Contracts;
using Profile.Domain.Services;
using Profile.Tests.Support;

namespace Profile.IntegrationTests;

/// <summary>Status codes, response contracts, and persistence for every Profile route.</summary>
public sealed class ProfileEndpointTests(ProfileApiFactory factory) : IClassFixture<ProfileApiFactory>, IDisposable
{
    public void Dispose() => factory.ResetFailures();

    private static string ProfileRoute(Guid id) => $"/profiles/{id:D}";
    private static string PictureRoute(Guid id) => $"/profiles/{id:D}/picture";

    private HttpClient SignedIn(Guid user) => factory.CreateDevice(TestJwtFactory.CreateToken(user));

    [Fact]
    public async Task Health_NoToken_Returns200()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new HealthResponse("Profile", "ok"), await response.Content.ReadFromJsonAsync<HealthResponse>());
    }

    [Fact]
    public async Task GetProfile_NoProfileYet_Returns404ProfileNotFound()
    {
        var user = Guid.NewGuid();

        var response = await SignedIn(user).GetAsync(ProfileRoute(user));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("profile_not_found", (await response.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);
    }

    [Fact]
    public async Task GetPicture_NoProfileYet_Returns404PictureNotFound()
    {
        var user = Guid.NewGuid();

        var response = await SignedIn(user).GetAsync(PictureRoute(user));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("picture_not_found", (await response.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);
    }

    [Fact]
    public async Task PutPicture_ValidPng_Returns200AndPersistsProfile()
    {
        var user = Guid.NewGuid();
        var client = SignedIn(user);

        var put = await client.PutAsync(PictureRoute(user), ProfileRequests.Picture(TestImages.Png(), "image/png"));

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        var body = (await put.Content.ReadFromJsonAsync<ProfileResponse>())!;
        Assert.Equal(user, body.UserId);
        Assert.True(body.HasPicture);
        Assert.Equal(PictureRoute(user), body.PictureUrl);
        Assert.Equal("image/png", body.PictureContentType);

        var stored = await factory.Repository.GetAsync(user, CancellationToken.None);
        Assert.NotNull(stored);
        Assert.Equal("image/png", stored.PictureContentType);
        Assert.Contains(stored.PictureObjectKey!, factory.Store.Keys);

        var get = await client.GetFromJsonAsync<ProfileResponse>(ProfileRoute(user));
        Assert.Equal(body, get);
    }

    [Fact]
    public async Task PutPicture_ResponseNeverExposesStorageDetails()
    {
        var user = Guid.NewGuid();

        var put = await SignedIn(user).PutAsync(PictureRoute(user), ProfileRequests.Picture(TestImages.Png(), "image/png"));
        var json = await put.Content.ReadAsStringAsync();

        Assert.DoesNotContain("supabase", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("profile-pictures", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(".png\"", json);   // no object key
        Assert.DoesNotContain("token", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetPicture_AfterUpload_ReturnsSameBytesWithPrivateHeaders()
    {
        var user = Guid.NewGuid();
        var client = SignedIn(user);
        var jpeg = TestImages.Jpeg(width: 32, height: 32);
        await client.PutAsync(PictureRoute(user), ProfileRequests.Picture(jpeg, "image/jpeg"));

        var response = await client.GetAsync(PictureRoute(user));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/jpeg", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal(jpeg, await response.Content.ReadAsByteArrayAsync());
        Assert.True(response.Headers.CacheControl!.NoStore);
        Assert.True(response.Headers.CacheControl.Private);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task PutPicture_SecondUpload_ReplacesPictureAndRemovesOldObject()
    {
        var user = Guid.NewGuid();
        var client = SignedIn(user);
        await client.PutAsync(PictureRoute(user), ProfileRequests.Picture(TestImages.Png(), "image/png"));
        var oldKey = (await factory.Repository.GetAsync(user, CancellationToken.None))!.PictureObjectKey!;

        var jpeg = TestImages.Jpeg();
        var put = await client.PutAsync(PictureRoute(user), ProfileRequests.Picture(jpeg, "image/jpeg"));

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.DoesNotContain(oldKey, factory.Store.Keys);
        Assert.Equal(jpeg, await client.GetByteArrayAsync(PictureRoute(user)));
    }

    [Fact]
    public async Task PutPicture_ExactlyTwoMegabytes_Returns200()
    {
        var user = Guid.NewGuid();
        var png = TestImages.Png(totalSize: ProfileImageRules.MaxBytes);

        var put = await SignedIn(user).PutAsync(PictureRoute(user), ProfileRequests.Picture(png, "image/png"));

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
    }

    public static TheoryData<string, byte[], string?, HttpStatusCode, string> RejectedUploads => new()
    {
        { "gif declared as gif", TestImages.Gif(), "image/gif", HttpStatusCode.BadRequest, "unsupported_format" },
        { "no part content type", TestImages.Png(), null, HttpStatusCode.BadRequest, "unsupported_format" },
        { "gif declared as png", TestImages.Gif(), "image/png", HttpStatusCode.BadRequest, "invalid_image" },
        { "jpeg declared as png", TestImages.Jpeg(), "image/png", HttpStatusCode.BadRequest, "invalid_image" },
        { "html declared as jpeg", "<html><script>x()</script></html>"u8.ToArray(), "image/jpeg", HttpStatusCode.BadRequest, "invalid_image" },
        { "truncated png", TestImages.Png()[..^12], "image/png", HttpStatusCode.BadRequest, "invalid_image" },
        { "empty file", [], "image/png", HttpStatusCode.BadRequest, "invalid_image" },
        { "one byte over 2 MB", TestImages.Png(totalSize: ProfileImageRules.MaxBytes + 1), "image/png", HttpStatusCode.RequestEntityTooLarge, "file_too_large" },
    };

    [Theory]
    [MemberData(nameof(RejectedUploads))]
    public async Task PutPicture_RejectedFile_ReturnsErrorAndLeavesProfileUnchanged(
        string scenario, byte[] content, string? contentType, HttpStatusCode expectedStatus, string expectedCode)
    {
        var user = Guid.NewGuid();
        var client = SignedIn(user);
        var original = TestImages.Png(width: 7, height: 7);
        await client.PutAsync(PictureRoute(user), ProfileRequests.Picture(original, "image/png"));
        var before = await client.GetFromJsonAsync<ProfileResponse>(ProfileRoute(user));
        var keysBefore = factory.Store.Keys.Count;

        var put = await client.PutAsync(PictureRoute(user), ProfileRequests.Picture(content, contentType));

        Assert.True(expectedStatus == put.StatusCode, $"{scenario}: expected {expectedStatus}, got {put.StatusCode}");
        Assert.Equal(expectedCode, (await put.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);
        Assert.Equal(before, await client.GetFromJsonAsync<ProfileResponse>(ProfileRoute(user)));
        Assert.Equal(original, await client.GetByteArrayAsync(PictureRoute(user)));
        Assert.Equal(keysBefore, factory.Store.Keys.Count);
    }

    [Fact]
    public async Task PutPicture_WrongPartName_Returns400MissingFile()
    {
        var user = Guid.NewGuid();

        var put = await SignedIn(user).PutAsync(PictureRoute(user), ProfileRequests.Picture(TestImages.Png(), "image/png", partName: "image"));

        Assert.Equal(HttpStatusCode.BadRequest, put.StatusCode);
        Assert.Equal("missing_file", (await put.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);
    }

    [Fact]
    public async Task PutPicture_RawBodyNotMultipart_Returns400MissingFile()
    {
        var user = Guid.NewGuid();
        var body = new ByteArrayContent(TestImages.Png());
        body.Headers.ContentType = new("image/png");

        var put = await SignedIn(user).PutAsync(PictureRoute(user), body);

        Assert.Equal(HttpStatusCode.BadRequest, put.StatusCode);
        Assert.Equal("missing_file", (await put.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);
    }

    [Fact]
    public async Task PutPicture_FileNameExtensionIsIgnored()
    {
        var user = Guid.NewGuid();

        var put = await SignedIn(user).PutAsync(PictureRoute(user),
            ProfileRequests.Picture(TestImages.Gif(), "image/png", fileName: "innocent.png"));

        Assert.Equal(HttpStatusCode.BadRequest, put.StatusCode);
    }

    [Fact]
    public async Task GetProfile_MalformedUserId_Returns404RouteNotMatched()
    {
        var response = await SignedIn(Guid.NewGuid()).GetAsync("/profiles/not-a-guid");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("image/png")]
    [InlineData("image/jpeg")]
    public async Task PutPicture_MaximumDimensions_AreReturnedToAnotherOwnerClient(string contentType)
    {
        var user = Guid.NewGuid();
        var limit = ProfileImageRules.MaxDimension;
        var bytes = contentType == "image/png" ? TestImages.Png(limit, limit) : TestImages.Jpeg(limit, limit);
        using var first = SignedIn(user);
        using var second = SignedIn(user);
        var put = await first.PutAsync(PictureRoute(user), ProfileRequests.Picture(bytes, contentType));
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        var response = await second.GetAsync(PictureRoute(user));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(contentType, response.Content.Headers.ContentType!.MediaType);
        Assert.Equal(bytes, await response.Content.ReadAsByteArrayAsync());
    }

    [Theory]
    [InlineData("image/png", true)]
    [InlineData("image/png", false)]
    [InlineData("image/jpeg", true)]
    [InlineData("image/jpeg", false)]
    public async Task PutPicture_ExcessiveDimension_Returns400AndKeepsProfileObjectAndBytes(string contentType, bool overWidth)
    {
        var user = Guid.NewGuid();
        using var client = SignedIn(user);
        var original = TestImages.Png();
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsync(PictureRoute(user), ProfileRequests.Picture(original, "image/png"))).StatusCode);
        var before = await client.GetFromJsonAsync<ProfileResponse>(ProfileRoute(user));
        var oldKey = (await factory.Repository.GetAsync(user, CancellationToken.None))!.PictureObjectKey;
        var keyCount = factory.Store.Keys.Count;
        var width = overWidth ? ProfileImageRules.MaxDimension + 1 : 1;
        var height = overWidth ? 1 : ProfileImageRules.MaxDimension + 1;
        var invalid = contentType == "image/png" ? TestImages.Png(width, height) : TestImages.Jpeg(width, height);
        var rejected = await client.PutAsync(PictureRoute(user), ProfileRequests.Picture(invalid, contentType));
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        var error = await rejected.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal("invalid_image", error!.Code);
        Assert.Contains("2048 x 2048", error.Title);
        Assert.Equal(before, await client.GetFromJsonAsync<ProfileResponse>(ProfileRoute(user)));
        Assert.Equal(oldKey, (await factory.Repository.GetAsync(user, CancellationToken.None))!.PictureObjectKey);
        Assert.Equal(keyCount, factory.Store.Keys.Count);
        using var second = SignedIn(user);
        Assert.Equal(original, await second.GetByteArrayAsync(PictureRoute(user)));
    }
}
