using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Profile.Api.Contracts;
using Profile.Tests.Support;

namespace Profile.IntegrationTests;

/// <summary>Authentication (M4-09.3, #77) and the ProfileOwner policy.</summary>
public sealed class ProfileAuthTests(ProfileApiFactory factory) : IClassFixture<ProfileApiFactory>
{
    public static TheoryData<string, string> ProtectedRoutes => new()
    {
        { "GET", "/profiles/{0}" },
        { "GET", "/profiles/{0}/picture" },
        { "PUT", "/profiles/{0}/picture" },
    };

    private static HttpRequestMessage Request(string method, string template, Guid user, string? token)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), string.Format(template, user.ToString("D")));
        if (method == "PUT") request.Content = ProfileRequests.Picture(TestImages.Png(), "image/png");
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private async Task<HttpStatusCode> SendAsync(string method, string template, Guid user, string? token) =>
        (await factory.CreateClient().SendAsync(Request(method, template, user, token))).StatusCode;

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_NoToken_Returns401(string method, string route)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(method, route, Guid.NewGuid(), null));
    }

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_MalformedToken_Returns401(string method, string route)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(method, route, Guid.NewGuid(), "this.is.not.a.jwt"));
    }

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_ExpiredToken_Returns401(string method, string route)
    {
        var user = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(method, route, user, TestJwtFactory.CreateExpiredToken(user)));
    }

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_WrongIssuerToken_Returns401(string method, string route)
    {
        var user = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(method, route, user, TestJwtFactory.CreateWrongIssuerToken(user)));
    }

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_WrongAudienceToken_Returns401(string method, string route)
    {
        var user = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(method, route, user, TestJwtFactory.CreateWrongAudienceToken(user)));
    }

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_UntrustedSigningKey_Returns401(string method, string route)
    {
        var user = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(method, route, user, TestJwtFactory.CreateUntrustedToken(user)));
    }

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_UnsignedToken_Returns401(string method, string route)
    {
        var user = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(method, route, user, TestJwtFactory.CreateUnsignedToken(user)));
    }

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_ValidTokenWithoutSubject_Returns403(string method, string route)
    {
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(method, route, Guid.NewGuid(), TestJwtFactory.CreateTokenWithoutSubject()));
    }

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_ValidTokenForOwnProfile_PassesAuth(string method, string route)
    {
        var user = Guid.NewGuid();
        var status = await SendAsync(method, route, user, TestJwtFactory.CreateToken(user));
        Assert.NotEqual(HttpStatusCode.Unauthorized, status);
        Assert.NotEqual(HttpStatusCode.Forbidden, status);
    }

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task ProtectedRoute_ValidTokenForAnotherUsersId_Returns403(string method, string route)
    {
        var caller = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(method, route, Guid.NewGuid(), TestJwtFactory.CreateToken(caller)));
    }

    [Fact]
    public async Task ProtectedRoute_NoRoleClaimNeeded_StudentWithoutRoleCanManageOwnProfile()
    {
        var user = Guid.NewGuid();
        var client = factory.CreateDevice(TestJwtFactory.CreateToken(user));

        var put = await client.PutAsync($"/profiles/{user:D}/picture", ProfileRequests.Picture(TestImages.Png(), "image/png"));

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
    }

    [Fact]
    public async Task ProtectedRoute_StaffRoleDoesNotGrantAccessToOthersProfiles()
    {
        var staff = factory.CreateDevice(TestJwtFactory.CreateToken(Guid.NewGuid(), new Claim("user_role", "staff")));

        var response = await staff.GetAsync($"/profiles/{Guid.NewGuid():D}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AnotherUser_CannotReadOrReplacePicture_AndPictureIsUnchanged()
    {
        var owner = Guid.NewGuid();
        var ownerClient = factory.CreateDevice(TestJwtFactory.CreateToken(owner));
        var original = TestImages.Png(width: 9, height: 9);
        await ownerClient.PutAsync($"/profiles/{owner:D}/picture", ProfileRequests.Picture(original, "image/png"));
        var before = await ownerClient.GetFromJsonAsync<ProfileResponse>($"/profiles/{owner:D}");

        var intruder = factory.CreateDevice(TestJwtFactory.CreateToken(Guid.NewGuid()));
        var read = await intruder.GetAsync($"/profiles/{owner:D}/picture");
        var replace = await intruder.PutAsync($"/profiles/{owner:D}/picture", ProfileRequests.Picture(TestImages.Jpeg(), "image/jpeg"));

        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, replace.StatusCode);
        Assert.Empty(await read.Content.ReadAsByteArrayAsync());
        Assert.Equal(before, await ownerClient.GetFromJsonAsync<ProfileResponse>($"/profiles/{owner:D}"));
        Assert.Equal(original, await ownerClient.GetByteArrayAsync($"/profiles/{owner:D}/picture"));
    }
}
