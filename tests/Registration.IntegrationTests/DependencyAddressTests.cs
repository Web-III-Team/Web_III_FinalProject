using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Configuration;
using Registration.Api.Services;
using Registration.Data.Repositories;

namespace Registration.IntegrationTests;
public sealed class DependencyAddressTests
{
    [Theory]
    [InlineData("Production", "http://localhost:5102", false)]
    [InlineData("Staging", "http://127.0.0.1:5102", false)]
    [InlineData("Development", "http://localhost:5102", true)]
    [InlineData("Testing", "http://127.0.0.1:5102", true)]
    [InlineData("Production", "https://events.example.test", true)]
    [InlineData("Development", "http://events.example.test", false)]
    [InlineData("Development", "https://user:password@events.example.test", false)]
    [InlineData("Development", "https://events.example.test?secret=x", false)]
    public async Task OnlyHttpsOrExplicitLocalDevelopmentCanReceiveBearer(string environment, string address, bool allowed)
    {
        var eventId = Guid.NewGuid();
        var repo = new InMemoryRegistrationSettingsRepository();
        var factory = new Factory(eventId);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["EventPlanning:BaseUrl"] = address }).Build();
        var env = new TestHostEnvironment { EnvironmentName = environment };
        var service = new RegistrationSettingsService(repo, factory, config, env);
        var result = await service.ConfigureAsync(new(eventId, 2, DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow.AddHours(1)), "test-token", default);
        Assert.Equal(allowed ? 1 : 0, factory.Calls);
        if (allowed) Assert.Null(result.Error);
        else
        {
            Assert.Equal(503, result.Error?.Status);
            Assert.Null(await repo.GetAsync(eventId, default));
        }
    }
    private sealed class Factory(Guid eventId) : IHttpClientFactory
    {
        public int Calls;
        public HttpClient CreateClient(string name) { Calls++; return new(new Handler(eventId)); }
    }
    private sealed class Handler(Guid id) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("test-token", request.Headers.Authorization?.Parameter);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { id, status = "published" }) });
        }
    }
}

internal sealed class TestHostEnvironment : IHostEnvironment
{
    public string EnvironmentName { get; set; } = "Development";
    public string ApplicationName { get; set; } = "Test";
    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
