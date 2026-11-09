using System.Net;
using System.Text.Json;

namespace Attendance.IntegrationTests;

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
        foreach (var path in new[] { "/check-in-sessions", "/check-in-sessions/{eventId}",
            "/check-in-sessions/{eventId}/close", "/check-in-sessions/{eventId}/check-ins", "/attendance/{id}" })
            Assert.True(paths.TryGetProperty(path, out _), $"Missing {path} from Swagger.");
        var post = paths.GetProperty("/check-in-sessions/{eventId}/check-ins").GetProperty("post");
        Assert.Equal("Check in an actively registered attendee", post.GetProperty("summary").GetString());
        Assert.True(post.GetProperty("responses").TryGetProperty("201", out _));
        Assert.True(post.GetProperty("responses").TryGetProperty("503", out _));
    }
}
