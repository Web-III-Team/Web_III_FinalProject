using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Events.Api.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Events.Api.Security;

namespace Events.IntegrationTests;

public sealed class SecurityTests(SecurityFactory factory) : IClassFixture<SecurityFactory>
{
    [Fact]
    public async Task Access_NoToken_Returns401AndBearerChallenge()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/access");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, value => value.Scheme == "Bearer");
    }

    public static TheoryData<string, string, string?, string> ProtectedRoutesWithInvalidTokens()
    {
        const string eventPath = "/events/aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
        const string clubId = "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb";
        var start = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var create = new CreateEventRequest(clubId, TestTokens.Subject, "Workshop", null, start, start.AddHours(1));
        var update = new UpdateEventRequest("Updated workshop", null, start, start.AddHours(1), 1);
        var transition = JsonSerializer.Serialize(new EventTransitionRequest(1));
        (string Method, string Path, string? Json)[] routes =
        [
            ("GET", "/access", null),
            ("POST", "/access", null),
            ("POST", "/events", JsonSerializer.Serialize(create)),
            ("GET", eventPath, null),
            ("PUT", eventPath, JsonSerializer.Serialize(update)),
            ("POST", $"{eventPath}/publish", transition),
            ("POST", $"{eventPath}/cancel", transition)
        ];

        string[] scenarios = ["malformed", "expired", "issuer", "audience", "signature"];
        var data = new TheoryData<string, string, string?, string>();
        foreach (var (method, path, json) in routes)
        {
            foreach (var scenario in scenarios)
                data.Add(method, path, json, scenario);
        }

        data.Add("GET", "/access", null, "unsigned");
        data.Add("GET", "/access", null, "no-expiry");
        return data;
    }

    [Theory]
    [MemberData(nameof(ProtectedRoutesWithInvalidTokens))]
    public async Task ProtectedRoute_InvalidToken_Returns401AndBearerChallenge(
        string method, string path, string? json, string scenario)
    {
        var token = scenario switch
        {
            "malformed" => "this.is.not.a.jwt",
            "signature" => factory.Tokens.Create(wrongKey: true),
            "unsigned" => factory.Tokens.Create(unsigned: true),
            "expired" => factory.Tokens.Create(expired: true),
            "no-expiry" => factory.Tokens.Create(expires: false),
            "issuer" => factory.Tokens.Create(issuer: "https://wrong.example.test"),
            "audience" => factory.Tokens.Create(audience: "wrong-api"),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (json is not null)
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, value => value.Scheme == "Bearer");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("unrelated")]
    [InlineData("Staff")]
    public async Task Access_ValidTokenWithoutRecognizedRole_Returns403(string? role)
    {
        using var response = await SendAsync(HttpMethod.Get, factory.Tokens.Create(role: role));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Access_MissingSubject_Returns403(string? subject)
    {
        using var response = await SendAsync(HttpMethod.Get, factory.Tokens.Create(subject: subject));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Access_RoleOnlyInUserMetadata_Returns403()
    {
        using var response = await SendAsync(HttpMethod.Get,
            factory.Tokens.Create(role: null, forgedMetadata: true));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("student")]
    [InlineData("organizer")]
    [InlineData("staff")]
    public async Task Access_ReadRole_ReturnsValidatedIdentity(string role)
    {
        using var response = await SendAsync(HttpMethod.Get, factory.Tokens.Create(role: role));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Events", json.RootElement.GetProperty("service").GetString());
        Assert.Equal(TestTokens.Subject, json.RootElement.GetProperty("subject").GetString());
        Assert.Equal("EventsRead", json.RootElement.GetProperty("policy").GetString());
    }

    [Theory]
    [InlineData("student", false)]
    [InlineData("organizer", true)]
    [InlineData("staff", true)]
    public async Task Access_WriteRole_EnforcesOperationPolicy(string role, bool allowed)
    {
        using var response = await SendAsync(HttpMethod.Post, factory.Tokens.Create(role: role));
        Assert.Equal(allowed ? HttpStatusCode.OK : HttpStatusCode.Forbidden, response.StatusCode);
        if (allowed)
        {
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal("EventsWrite",
                json.RootElement.GetProperty("policy").GetString());
        }
    }

    [Fact]
    public async Task Access_WriteWithoutToken_Returns401()
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsync("/access", null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Health_NoToken_Returns200()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Access_NoProviderConfiguration_RejectsTokenWhileHealthWorks()
    {
        using var unconfigured = factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["Auth:Authority"] = "", ["Auth:Audience"] = "" })));
        using var client = unconfigured.CreateClient();
        using var health = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", factory.Tokens.Create());
        using var response = await client.GetAsync("/access");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("http://identity.example.test", TestTokens.Audience)]
    [InlineData(TestTokens.Issuer, "")]
    [InlineData("", TestTokens.Audience)]
    public void BearerOptions_InvalidProviderConfiguration_RejectsConfiguration(string authority, string audience)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Auth:Authority"] = authority, ["Auth:Audience"] = audience }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddApiSecurity();
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>();
        var exception = Assert.Throws<InvalidOperationException>(() => options.Get(JwtBearerDefaults.AuthenticationScheme));
        Assert.Contains("Auth:Authority", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OpenApi_Development_DocumentsProtectedAccessAndPublicHealth()
    {
        using var development = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var client = development.CreateClient();
        using var response = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        var scheme = root.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", scheme.GetProperty("type").GetString());
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
        var paths = root.GetProperty("paths");
        var health = paths.GetProperty("/health").GetProperty("get");
        Assert.True(!health.TryGetProperty("security", out var security) || security.GetArrayLength() == 0);
        foreach (var verb in new[] { "get", "post" })
        {
            var operation = paths.GetProperty("/access").GetProperty(verb);
            Assert.True(operation.GetProperty("security")[0].TryGetProperty("Bearer", out _));
            Assert.True(operation.GetProperty("responses").TryGetProperty("401", out _));
            Assert.True(operation.GetProperty("responses").TryGetProperty("403", out _));
        }
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string token)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(method, "/access");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }
}
