using System.Net;
using System.Text.Json;

namespace Registration.IntegrationTests;

public sealed class OpenApiTests(SecurityHost factory) : IClassFixture<SecurityHost>
{
    [Fact]
    public async Task DevelopmentSwaggerDescribesBusinessRoutes()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = doc.RootElement.GetProperty("paths");
        foreach (var path in new[] { "/registration-events", "/registration-events/{eventId}",
            "/registrations", "/registrations/{id}", "/registrations/{id}/cancel" })
            Assert.True(paths.TryGetProperty(path, out _), $"Missing {path} from Swagger.");
        var post = paths.GetProperty("/registrations").GetProperty("post");
        Assert.Equal("Register the authenticated student for an event", post.GetProperty("summary").GetString());
        Assert.True(post.GetProperty("responses").TryGetProperty("201", out _));
        Assert.True(post.GetProperty("responses").TryGetProperty("409", out _));
    }
}
