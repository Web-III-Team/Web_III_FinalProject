using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Profile.Api.Contracts;
using Profile.Domain.Services;
using Profile.Tests.Support;

namespace Profile.IntegrationTests;

/// <summary>
/// M5-08 (#98): per-user upload rate limit through the real endpoint. Each test gets its own host and fake clock, so
/// windows are moved by advancing the clock, never by sleeping.
/// </summary>
public sealed class ProfileRateLimitTests(ProfileApiFactory baseFactory) : IClassFixture<ProfileApiFactory>
{
    private const int Limit = ProfileImageRules.MaxUploadsPerWindow;

    private (WebApplicationFactory<Program> Host, FixedTimeProvider Clock) NewHost()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero));
        var host = baseFactory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(clock)));
        return (host, clock);
    }

    private static HttpClient Device(WebApplicationFactory<Program> host, Guid user)
    {
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", TestJwtFactory.CreateToken(user));
        return client;
    }

    private static Task<HttpResponseMessage> Upload(HttpClient client, Guid user, byte[]? image = null, string type = "image/png") =>
        client.PutAsync($"/profiles/{user:D}/picture", ProfileRequests.Picture(image ?? TestImages.Png(), type));

    private static async Task UseAllowance(HttpClient client, Guid user)
    {
        for (var i = 0; i < Limit; i++)
            Assert.Equal(HttpStatusCode.OK, (await Upload(client, user)).StatusCode);
    }

    [Fact]
    public async Task Uploads_UpToTheLimit_AllSucceed()
    {
        var (host, _) = NewHost();
        var user = Guid.NewGuid();

        await UseAllowance(Device(host, user), user);
    }

    [Fact]
    public async Task UploadOverTheLimit_Returns429WithRetryAfterAndErrorBody()
    {
        var (host, _) = NewHost();
        var user = Guid.NewGuid();
        var client = Device(host, user);
        await UseAllowance(client, user);

        var response = await Upload(client, user);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal(TimeSpan.FromHours(1), response.Headers.RetryAfter?.Delta);
        Assert.Equal(new ApiErrorResponse(429, "Too many uploads. Wait a while before trying again.", "too_many_uploads"),
            await response.Content.ReadFromJsonAsync<ApiErrorResponse>());
    }

    [Fact]
    public async Task RejectedUpload_LeavesTheSavedPictureUnchanged()
    {
        var (host, _) = NewHost();
        var user = Guid.NewGuid();
        var client = Device(host, user);
        var last = TestImages.Png(width: 33, height: 33);
        for (var i = 0; i < Limit - 1; i++) await Upload(client, user);
        Assert.Equal(HttpStatusCode.OK, (await Upload(client, user, last)).StatusCode);
        var before = await client.GetFromJsonAsync<ProfileResponse>($"/profiles/{user:D}");

        var rejected = await Upload(client, user, TestImages.Jpeg(), "image/jpeg");

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal(before, await client.GetFromJsonAsync<ProfileResponse>($"/profiles/{user:D}"));
        Assert.Equal(last, await client.GetByteArrayAsync($"/profiles/{user:D}/picture"));
    }

    [Fact]
    public async Task OtherUsers_KeepTheirOwnAllowance()
    {
        var (host, _) = NewHost();
        var limited = Guid.NewGuid();
        await UseAllowance(Device(host, limited), limited);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Upload(Device(host, limited), limited)).StatusCode);

        var other = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.OK, (await Upload(Device(host, other), other)).StatusCode);
    }

    [Fact]
    public async Task NewSignInOnAnotherDevice_SharesTheSameAllowance()
    {
        var (host, _) = NewHost();
        var user = Guid.NewGuid();
        await UseAllowance(Device(host, user), user);

        // A second, independently issued token for the same account is still the same user.
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Upload(Device(host, user), user)).StatusCode);
    }

    [Fact]
    public async Task AfterTheWindow_UploadsAreAllowedAgain()
    {
        var (host, clock) = NewHost();
        var user = Guid.NewGuid();
        var client = Device(host, user);
        await UseAllowance(client, user);

        clock.Advance(TimeSpan.FromMinutes(59));
        var stillLimited = await Upload(client, user);
        Assert.Equal(HttpStatusCode.TooManyRequests, stillLimited.StatusCode);
        Assert.Equal(TimeSpan.FromMinutes(1), stillLimited.Headers.RetryAfter?.Delta);

        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(HttpStatusCode.OK, (await Upload(client, user)).StatusCode);
    }

    [Fact]
    public async Task InvalidFiles_CountTowardTheLimit()
    {
        var (host, _) = NewHost();
        var user = Guid.NewGuid();
        var client = Device(host, user);
        for (var i = 0; i < Limit; i++)
            Assert.Equal(HttpStatusCode.BadRequest, (await Upload(client, user, TestImages.Gif(), "image/gif")).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await Upload(client, user)).StatusCode);
    }

    [Fact]
    public async Task ReadingThePicture_IsNotLimited()
    {
        var (host, _) = NewHost();
        var user = Guid.NewGuid();
        var client = Device(host, user);
        await UseAllowance(client, user);

        for (var i = 0; i < Limit + 5; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/profiles/{user:D}")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/profiles/{user:D}/picture")).StatusCode);
        }
    }

    [Fact]
    public async Task WhileLimited_AnonymousStillGets401_AndOtherUsersStillGet403()
    {
        var (host, _) = NewHost();
        var owner = Guid.NewGuid();
        await UseAllowance(Device(host, owner), owner);

        var anonymous = await host.CreateClient().PutAsync($"/profiles/{owner:D}/picture", ProfileRequests.Picture(TestImages.Png(), "image/png"));
        var intruder = await Upload(Device(host, Guid.NewGuid()), owner);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, intruder.StatusCode);
    }

    [Fact]
    public async Task DeniedRequests_DoNotUseTheOwnersAllowance()
    {
        var (host, _) = NewHost();
        var owner = Guid.NewGuid();
        var intruder = Device(host, Guid.NewGuid());
        for (var i = 0; i < Limit * 2; i++)
            Assert.Equal(HttpStatusCode.Forbidden, (await Upload(intruder, owner)).StatusCode);

        await UseAllowance(Device(host, owner), owner);
    }
}
