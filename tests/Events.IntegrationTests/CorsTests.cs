using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Events.IntegrationTests;

/// <summary>
/// Browser access for the Clubs &amp; Events client (M5 all-clients). Only a configured origin gets CORS headers, only
/// the methods that client uses are allowed, and authentication behaves exactly as before.
/// </summary>
public sealed class CorsTests(SecurityFactory factory) : IClassFixture<SecurityFactory>
{
    private const string ClientOrigin = "https://clubs-client.example.test";
    private const string UntrustedOrigin = "https://evil.example.test";

    private WebApplicationFactory<Events.Api.Program> WithAllowedOrigin() =>
        factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["Cors:AllowedOrigins:0"] = ClientOrigin })));

    private static HttpRequestMessage Preflight(string origin, string method, string path = "/access")
    {
        var request = new HttpRequestMessage(HttpMethod.Options, path);
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", method);
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        return request;
    }

    private static string? AllowOrigin(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values) ? values.Single() : null;

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    public async Task Preflight_FromConfiguredOrigin_IsAllowedForTheClientsMethods(string method)
    {
        using var response = await WithAllowedOrigin().CreateClient().SendAsync(Preflight(ClientOrigin, method));

        Assert.Equal(ClientOrigin, AllowOrigin(response));
        Assert.Contains(method, response.Headers.GetValues("Access-Control-Allow-Methods").Single());
        var headers = response.Headers.GetValues("Access-Control-Allow-Headers").Single().ToLowerInvariant();
        Assert.Contains("authorization", headers);
        Assert.Contains("content-type", headers);
    }

    [Fact]
    public async Task Preflight_FromUntrustedOrigin_GetsNoCorsHeaders()
    {
        using var response = await WithAllowedOrigin().CreateClient().SendAsync(Preflight(UntrustedOrigin, "GET"));

        Assert.Null(AllowOrigin(response));
    }

    [Theory]
    [InlineData("DELETE")]
    [InlineData("PATCH")]
    public async Task Preflight_ForAMethodTheClientDoesNotUse_IsNotAllowed(string method)
    {
        using var response = await WithAllowedOrigin().CreateClient().SendAsync(Preflight(ClientOrigin, method));

        Assert.False(response.Headers.TryGetValues("Access-Control-Allow-Methods", out var methods)
            && methods.Single().Contains(method), $"{method} must not be allowed");
    }

    [Fact]
    public async Task NoConfiguredOrigins_AllowsNoBrowserOrigin()
    {
        using var response = await factory.CreateClient().SendAsync(Preflight(ClientOrigin, "GET"));

        Assert.Null(AllowOrigin(response));
    }

    [Fact]
    public async Task SimpleRequest_FromConfiguredOrigin_GetsTheCorsHeader()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("Origin", ClientOrigin);

        using var response = await WithAllowedOrigin().CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ClientOrigin, AllowOrigin(response));
    }

    [Fact]
    public async Task SimpleRequest_FromUntrustedOrigin_GetsNoCorsHeader()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("Origin", UntrustedOrigin);

        using var response = await WithAllowedOrigin().CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(AllowOrigin(response));
    }

    [Fact]
    public async Task AllowedOrigin_DoesNotBypassAuthentication()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/access");
        request.Headers.Add("Origin", ClientOrigin);

        using var response = await WithAllowedOrigin().CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AllowedOrigin_WithAValidToken_StillReachesTheProtectedRoute()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/access");
        request.Headers.Add("Origin", ClientOrigin);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", factory.Tokens.Create());

        using var response = await WithAllowedOrigin().CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ClientOrigin, AllowOrigin(response));
    }
}
