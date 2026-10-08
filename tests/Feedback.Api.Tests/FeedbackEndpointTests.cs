using System.Net;
using System.Text.Json;
using Feedback.Api.Domain;
using Feedback.Api.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Feedback.Api.Tests;

public sealed class FeedbackEndpointTests
{
    [Theory]
    [InlineData("11111111-1111-4111-8111-111111111111", 3, 4.333333333333333, 0, 0, 1, 0, 2)]
    [InlineData("22222222-2222-4222-8222-222222222222", 1, 1d, 1, 0, 0, 0, 0)]
    public async Task Summary_ReturnsExactFieldsAndEventSpecificCounts(
        string eventId, int count, double average, int one, int two, int three, int four, int five)
    {
        await using var factory = new DemoFactory();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync($"/events/{eventId}/feedback-summary");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var body = json.RootElement;
        AssertSummaryFields(body, eventId, count);
        Assert.InRange(Math.Abs(body.GetProperty("averageRating").GetDouble() - average), 0, 1e-12);
        AssertCounts(body, count, [one, two, three, four, five]);
    }

    [Fact]
    public async Task UnknownEvent_ReturnsExactEmptySummary()
    {
        await using var factory = new DemoFactory();
        using var client = factory.CreateClient();
        const string eventId = "99999999-9999-4999-8999-999999999999";
        using var response = await client.GetAsync($"/events/{eventId}/feedback-summary");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var body = json.RootElement;
        AssertSummaryFields(body, eventId, 0);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("averageRating").ValueKind);
        AssertCounts(body, 0, [0, 0, 0, 0, 0]);
    }

    [Theory]
    [InlineData("not-a-uuid")]
    [InlineData("11111111-1111-4111-8111-11111111111z")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task InvalidId_ReturnsExactErrorWithoutReadingRepository(string eventId)
    {
        var repository = new FailingRepository();
        await using var factory = new DemoFactory(repository: repository);
        using var client = factory.CreateClient();
        using var response = await client.GetAsync($"/events/{eventId}/feedback-summary");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var body = json.RootElement;
        Assert.Equal(new[] { "code", "status", "title" }, body.EnumerateObject().Select(p => p.Name).Order());
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        Assert.Equal("Invalid event ID", body.GetProperty("title").GetString());
        Assert.Equal("invalid_event_id", body.GetProperty("code").GetString());
        Assert.Equal(0, repository.Calls);
    }

    [Theory]
    [InlineData("Development", null)]
    [InlineData("Development", "false")]
    [InlineData("Development", "not-a-boolean")]
    [InlineData("Production", "true")]
    [InlineData("Staging", "true")]
    [InlineData("Production", "false")]
    public async Task UnsupportedConfiguration_FailsStartupClearly(string environment, string? sampleMode)
    {
        await using var factory = new DemoFactory(environment, sampleMode);
        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
        Assert.Equal(
            "Unsupported Feedback configuration. This demo requires the Development environment " +
            "and Feedback:UseSampleData=true. Database mode is not implemented; sample data is never a fallback.",
            exception.Message);
    }

    [Fact]
    public async Task RepositoryFailure_DoesNotReturnSampleSummary()
    {
        var repository = new FailingRepository();
        await using var factory = new DemoFactory(repository: repository);
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/events/11111111-1111-4111-8111-111111111111/feedback-summary");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(1, repository.Calls);
        Assert.DoesNotContain("\"ratingCounts\"", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Swagger_DescribesRouteSuccessErrorAndDemoLimitation()
    {
        await using var factory = new DemoFactory();
        using var client = factory.CreateClient();
        using var ui = await client.GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, ui.StatusCode);
        Assert.Contains("swagger-ui", await ui.Content.ReadAsStringAsync());

        using var response = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        Assert.Contains("Fictional, nonpersistent", root.GetProperty("info").GetProperty("description").GetString());
        var operation = root.GetProperty("paths").GetProperty("/events/{eventId}/feedback-summary").GetProperty("get");
        Assert.True(operation.GetProperty("responses").TryGetProperty("200", out _));
        Assert.True(operation.GetProperty("responses").TryGetProperty("400", out _));
    }

    private static void AssertSummaryFields(JsonElement body, string eventId, int count)
    {
        Assert.Equal(new[] { "averageRating", "eventId", "ratingCounts", "responseCount" },
            body.EnumerateObject().Select(p => p.Name).Order());
        Assert.Equal(eventId, body.GetProperty("eventId").GetString());
        Assert.Equal(count, body.GetProperty("responseCount").GetInt32());
    }

    private static void AssertCounts(JsonElement body, int count, int[] expected)
    {
        var buckets = body.GetProperty("ratingCounts").EnumerateObject().OrderBy(p => p.Name).ToArray();
        Assert.Equal(new[] { "1", "2", "3", "4", "5" }, buckets.Select(p => p.Name));
        var actual = buckets.Select(p => p.Value.GetInt32()).ToArray();
        Assert.Equal(expected, actual);
        Assert.All(actual, value => Assert.True(value >= 0));
        Assert.Equal(count, actual.Sum());
    }

    private sealed class DemoFactory(
        string environment = "Development", string? sampleMode = "true", IFeedbackRepository? repository = null)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["Feedback:UseSampleData"] = sampleMode }));
            if (repository is not null)
            {
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IFeedbackRepository>();
                    services.AddSingleton(repository);
                });
            }
        }
    }

    private sealed class FailingRepository : IFeedbackRepository
    {
        public int Calls { get; private set; }

        public Task<IReadOnlyList<FeedbackSubmission>> ListForEventAsync(Guid eventId, CancellationToken cancellationToken)
        {
            Calls++;
            throw new InvalidOperationException("Simulated repository failure.");
        }
    }
}
