using System.Net;
using System.Net.Http.Json;
using Profile.Api.Contracts;
using Profile.Tests.Support;

namespace Profile.IntegrationTests;

/// <summary>Dependency failures: no secret or storage details leak, and profile data stays consistent.</summary>
public sealed class ProfileFailureTests(ProfileApiFactory factory) : IClassFixture<ProfileApiFactory>, IDisposable
{
    public void Dispose() => factory.ResetFailures();

    private static readonly string[] ForbiddenFragments =
        ["supabase", "profile-pictures", "storage/v1", "apikey", "Bearer", "Exception", "   at ", "Host="];

    private static async Task AssertSafe503Async(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync();
        foreach (var fragment in ForbiddenFragments)
            Assert.DoesNotContain(fragment, raw, StringComparison.OrdinalIgnoreCase);
        var body = System.Text.Json.JsonSerializer.Deserialize<ApiErrorResponse>(raw, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.Equal(new ApiErrorResponse(503, "Profile storage is temporarily unavailable.", "storage_unavailable"), body);
    }

    private async Task<(Guid User, HttpClient Client, byte[] Original, ProfileResponse Before)> SeedAsync()
    {
        var user = Guid.NewGuid();
        var client = factory.CreateDevice(TestJwtFactory.CreateToken(user));
        var original = TestImages.Png(width: 5, height: 5);
        var put = await client.PutAsync($"/profiles/{user:D}/picture", ProfileRequests.Picture(original, "image/png"));
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        return (user, client, original, (await client.GetFromJsonAsync<ProfileResponse>($"/profiles/{user:D}"))!);
    }

    [Fact]
    public async Task PutPicture_StorageUploadFails_Returns503AndProfileUnchanged()
    {
        var (user, client, original, before) = await SeedAsync();
        var keys = factory.Store.Keys.ToHashSet();
        factory.Store.FailUploads = true;

        var put = await client.PutAsync($"/profiles/{user:D}/picture", ProfileRequests.Picture(TestImages.Jpeg(), "image/jpeg"));

        await AssertSafe503Async(put);
        factory.Store.FailUploads = false;
        Assert.Equal(before, await client.GetFromJsonAsync<ProfileResponse>($"/profiles/{user:D}"));
        Assert.Equal(original, await client.GetByteArrayAsync($"/profiles/{user:D}/picture"));
        Assert.Equal(keys, factory.Store.Keys.ToHashSet());
    }

    [Fact]
    public async Task PutPicture_DatabaseSaveFails_Returns503RemovesNewObjectAndProfileUnchanged()
    {
        var (user, client, original, before) = await SeedAsync();
        var keys = factory.Store.Keys.ToHashSet();
        factory.Repository.FailSaves = true;

        var put = await client.PutAsync($"/profiles/{user:D}/picture", ProfileRequests.Picture(TestImages.Jpeg(), "image/jpeg"));

        await AssertSafe503Async(put);
        factory.Repository.FailSaves = false;
        Assert.Equal(before, await client.GetFromJsonAsync<ProfileResponse>($"/profiles/{user:D}"));
        Assert.Equal(original, await client.GetByteArrayAsync($"/profiles/{user:D}/picture"));
        Assert.Equal(keys, factory.Store.Keys.ToHashSet());
    }

    [Fact]
    public async Task GetPicture_StorageReadFails_Returns503WithoutDetails()
    {
        var (user, client, _, _) = await SeedAsync();
        factory.Store.FailReads = true;

        await AssertSafe503Async(await client.GetAsync($"/profiles/{user:D}/picture"));
    }

    [Fact]
    public async Task GetProfile_DatabaseReadFails_Returns503WithoutDetails()
    {
        var (user, client, _, _) = await SeedAsync();
        factory.Repository.FailReads = true;

        await AssertSafe503Async(await client.GetAsync($"/profiles/{user:D}"));
    }

    [Fact]
    public async Task PutPicture_OldObjectDeleteFails_StillSucceedsWithNewPicture()
    {
        var (user, client, _, _) = await SeedAsync();
        factory.Store.FailDeletes = true;
        var jpeg = TestImages.Jpeg();

        var put = await client.PutAsync($"/profiles/{user:D}/picture", ProfileRequests.Picture(jpeg, "image/jpeg"));

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        factory.Store.FailDeletes = false;
        Assert.Equal(jpeg, await client.GetByteArrayAsync($"/profiles/{user:D}/picture"));
    }
}
