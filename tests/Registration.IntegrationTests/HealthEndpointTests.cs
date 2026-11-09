using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Registration.Api.Contracts;
using Registration.Data.Context;

namespace Registration.IntegrationTests;

public sealed class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> factory;

    public HealthEndpointTests(WebApplicationFactory<Program> factory)
    {
        this.factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Registration"] = "",
                    ["Client:AllowedOrigins:0"] = "http://localhost:5175"
                }));
        });
    }

    [Fact]
    public async Task Health_WithoutTokenOrDatabase_ReturnsServiceLiveness()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var health = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.Equal("Registration", health?.Service);
        Assert.Equal("ok", health?.Status);
    }

    [Fact]
    public void Persistence_WithoutConfiguration_FailsWithActionableMessage()
    {
        using var scope = factory.Services.CreateScope();
        var error = Assert.Throws<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<RegistrationDbContext>());
        Assert.Contains("ConnectionStrings__Registration", error.Message);
    }

    [Theory]
    [InlineData("http://localhost:5175", true)]
    [InlineData("https://untrusted.example", false)]
    public async Task Health_Cors_AllowsOnlyConfiguredClient(string origin, bool allowed)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("Origin", origin);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
        if (allowed)
        {
            Assert.Equal(origin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        }
    }
}
