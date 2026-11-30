using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Registration.Api.Contracts;
using Registration.Api.Services;
using Registration.Data.Repositories;
using Registration.Domain.Services;

namespace Registration.IntegrationTests;

public sealed class RegistrationSettingsServiceTests
{
    private static readonly Guid EventId = Guid.NewGuid();
    private static readonly ConfigureRegistrationRequest Request =
        new(EventId, 2, DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow.AddHours(1));

    [Fact]
    public async Task MissingDependencyFailsClosedWithoutWriting()
    {
        var repo = new InMemoryRegistrationSettingsRepository();
        var service = Make(repo, null, null);
        var result = await service.ConfigureAsync(Request, "test-token", default);
        Assert.Equal(503, result.Error?.Status);
        Assert.Null(await repo.GetAsync(EventId, default));
    }
    [Fact]
    public async Task UnpublishedEventIsRejectedWithoutWriting()
    {
        var repo = new InMemoryRegistrationSettingsRepository();
        var service = Make(repo, HttpStatusCode.OK, "draft");
        var result = await service.ConfigureAsync(Request, "test-token", default);
        Assert.Equal(400, result.Error?.Status);
        Assert.Null(await repo.GetAsync(EventId, default));
    }
    [Fact]
    public async Task PublishedEventCreatesOnceAndReportsRemainingCapacity()
    {
        var repo = new InMemoryRegistrationSettingsRepository();
        var service = Make(repo, HttpStatusCode.OK, "published");
        var first = await service.ConfigureAsync(Request, "test-token", default);
        var second = await service.ConfigureAsync(Request, "test-token", default);
        Assert.Null(first.Error);
        Assert.Equal(2, first.Value?.RemainingCapacity);
        Assert.Equal(409, second.Error?.Status);
    }
    [Fact]
    public async Task DownstreamFailureNeverCreatesConfiguration()
    {
        var repo = new InMemoryRegistrationSettingsRepository();
        var service = Make(repo, HttpStatusCode.ServiceUnavailable, null);
        var result = await service.ConfigureAsync(Request, "test-token", default);
        Assert.Equal(503, result.Error?.Status);
        Assert.Null(await repo.GetAsync(EventId, default));
    }
    private static RegistrationSettingsService Make(IRegistrationSettingsRepository repo,
        HttpStatusCode? status, string? eventStatus)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["EventPlanning:BaseUrl"] = status is null ? null : "http://localhost:5102" }).Build();
        return new(repo, new FakeFactory(status, eventStatus), config, new TestHostEnvironment { EnvironmentName = "Development" });
    }
    private sealed class FakeFactory(HttpStatusCode? status, string? eventStatus) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new FakeHandler(status, eventStatus));
    }
    private sealed class FakeHandler(HttpStatusCode? status, string? eventStatus) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var response = new HttpResponseMessage(status ?? HttpStatusCode.ServiceUnavailable);
            if (status == HttpStatusCode.OK)
                response.Content = new StringContent(JsonSerializer.Serialize(new { id = EventId, status = eventStatus }));
            return Task.FromResult(response);
        }
    }
}

