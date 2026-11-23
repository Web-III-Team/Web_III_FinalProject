using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Profile.IntegrationTests;

namespace Profile.E2ETests;

public sealed class ProfileClientOriginTests
{
    [Theory]
    [InlineData("http://localhost:5175", true)]
    [InlineData("http://localhost:5177", true)]
    [InlineData("http://localhost:5999", false)]
    public async Task DevelopmentSettingsAllowOnlyConfiguredClientOrigins(string origin, bool allowed)
    {
        using var factory = new ProfileApiFactory();
        using var host = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            // The shared factory selects Testing. Explicitly load the actual Development
            // settings so this regression checks the shipped client-origin configuration.
            builder.ConfigureAppConfiguration((context, config) =>
                config.AddJsonFile(Path.Combine(context.HostingEnvironment.ContentRootPath, "appsettings.Development.json"), optional: false)
                    .AddInMemoryCollection(new Dictionary<string, string?>
                    { ["Auth:Authority"] = TestJwtFactory.Issuer, ["Auth:Audience"] = TestJwtFactory.Audience }));
        });
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, $"/profiles/{Guid.NewGuid()}/picture");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "PUT");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        if (allowed)
        {
            Assert.Equal(origin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
            Assert.Contains("PUT", response.Headers.GetValues("Access-Control-Allow-Methods").SelectMany(value => value.Split(',')).Select(value => value.Trim()));
        }
        else Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
