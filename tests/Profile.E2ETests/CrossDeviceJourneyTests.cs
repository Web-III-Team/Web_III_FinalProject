using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Profile.Api.Contracts;
using Profile.IntegrationTests;
using Profile.Tests.Support;

namespace Profile.E2ETests;

// API-level journey: the real host and bearer middleware with isolated identity/storage doubles.
// Browser sign-in and real shared persistent storage require the separate manual demonstration.
public sealed class CrossDeviceJourneyTests
{
    [Fact]
    public async Task IndependentDevicesSeeReplacementAndLocalSignOutDoesNotSignOutOtherDevice()
    {
        using var factory = new ProfileApiFactory();
        var clock = new JourneyClock();
        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        var userId = Guid.NewGuid();
        var tokenA = TestJwtFactory.CreateToken(userId);
        var tokenB = TestJwtFactory.CreateToken(userId);
        Assert.NotEqual(tokenA, tokenB);
        using var a = Device(host, tokenA);
        using var b = Device(host, tokenB);
        var firstBytes = TestImages.Png(width: 4);
        var first = await Upload(a, userId, firstBytes);
        Assert.Equal(clock.GetUtcNow(), first.UpdatedAt);
        Assert.Equal(first, await ReadProfile(b, userId));
        await AssertPicture(b, userId, firstBytes);

        clock.Advance();
        var secondBytes = TestImages.Png(width: 7);
        var second = await Upload(a, userId, secondBytes);
        Assert.NotEqual(first.UpdatedAt, second.UpdatedAt);
        Assert.Equal(clock.GetUtcNow(), second.UpdatedAt);
        Assert.Equal(second, await ReadProfile(b, userId));
        await AssertPicture(b, userId, secondBytes);

        // Model local client logout only: don't claim server-side revocation of tokenA.
        a.DefaultRequestHeaders.Authorization = null;
        Assert.Null(a.DefaultRequestHeaders.Authorization);
        using var deniedProfile = await a.GetAsync($"/profiles/{userId}");
        using var deniedPicture = await a.GetAsync($"/profiles/{userId}/picture");
        using var deniedUpload = await a.PutAsync($"/profiles/{userId}/picture", ProfileRequests.Picture(firstBytes, "image/png"));
        Assert.Equal(HttpStatusCode.Unauthorized, deniedProfile.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, deniedPicture.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, deniedUpload.StatusCode);
        Assert.Equal(second, await ReadProfile(b, userId));
        await AssertPicture(b, userId, secondBytes);
    }

    [Fact]
    public async Task AnotherUserCannotReadOrReplacePictureAndOwnerDataRemainsUnchanged()
    {
        using var factory = new ProfileApiFactory();
        var owner = Guid.NewGuid();
        using var a = factory.CreateDevice(TestJwtFactory.CreateToken(owner));
        using var stranger = factory.CreateDevice(TestJwtFactory.CreateToken(Guid.NewGuid()));
        var originalBytes = TestImages.Png();
        var original = await Upload(a, owner, originalBytes);
        using var read = await stranger.GetAsync($"/profiles/{owner}");
        using var image = await stranger.GetAsync($"/profiles/{owner}/picture");
        using var replace = await stranger.PutAsync($"/profiles/{owner}/picture", ProfileRequests.Picture(TestImages.Png(width: 9), "image/png"));
        foreach (var response in new[] { read, image, replace }) Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(original, await ReadProfile(a, owner));
        await AssertPicture(a, owner, originalBytes);
    }

    [Fact]
    public async Task InvalidReplacementLeavesOtherDeviceOnPreviousPicture()
    {
        using var factory = new ProfileApiFactory();
        var user = Guid.NewGuid();
        using var a = factory.CreateDevice(TestJwtFactory.CreateToken(user));
        using var b = factory.CreateDevice(TestJwtFactory.CreateToken(user));
        var bytes = TestImages.Png();
        var original = await Upload(a, user, bytes);
        using var rejected = await a.PutAsync($"/profiles/{user}/picture", ProfileRequests.Picture("not-a-png"u8.ToArray(), "image/png"));
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Equal("invalid_image", (await rejected.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);
        Assert.Equal(original, await ReadProfile(b, user));
        await AssertPicture(b, user, bytes);
    }

    private static HttpClient Device(WebApplicationFactory<Program> host, string token)
    {
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
    private static async Task<ProfileResponse> Upload(HttpClient client, Guid user, byte[] bytes)
    {
        using var response = await client.PutAsync($"/profiles/{user}/picture", ProfileRequests.Picture(bytes, "image/png"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = (await response.Content.ReadFromJsonAsync<ProfileResponse>())!;
        Assert.Equal(user, profile.UserId);
        Assert.True(profile.HasPicture);
        Assert.Equal($"/profiles/{user}/picture", profile.PictureUrl);
        Assert.Equal("image/png", profile.PictureContentType);
        return profile;
    }
    private static async Task<ProfileResponse> ReadProfile(HttpClient client, Guid user)
    {
        using var response = await client.GetAsync($"/profiles/{user}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProfileResponse>())!;
    }
    private static async Task AssertPicture(HttpClient client, Guid user, byte[] expected)
    {
        using var response = await client.GetAsync($"/profiles/{user}/picture");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.Private);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal(expected, await response.Content.ReadAsByteArrayAsync());
    }
    private sealed class JourneyClock : TimeProvider
    {
        private DateTimeOffset now = new(2026, 11, 22, 18, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => now;
        public void Advance() => now = now.AddMinutes(1);
    }
}
