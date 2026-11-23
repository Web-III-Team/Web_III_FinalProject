using System.Net;
using System.Net.Http.Json;
using Clubs.Api.Contracts;
using Events.Api.Integration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace Events.IntegrationTests;

public sealed class ClubEligibilityClientTests : IClassFixture<SecurityFactory>
{
    private static readonly Guid Club = Guid.NewGuid();
    private static readonly Guid Organizer = Guid.NewGuid();

    [Theory]
    [InlineData(true, true, ClubEligibilityResult.Eligible)]
    [InlineData(false, true, ClubEligibilityResult.Inactive)]
    [InlineData(true, false, ClubEligibilityResult.NotOrganizer)]
    public async Task Eligibility_ValidPayload_ForwardsTokenAndChecksFlags(bool active, bool assigned, ClubEligibilityResult expected)
    {
        var handler = new Handler(request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal($"/clubs/{Club}/organizers/{Organizer}/eligibility", request.RequestUri?.PathAndQuery);
            Assert.Null(request.Content);
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal("test-token", request.Headers.Authorization?.Parameter);
            return new(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ClubEligibilityResponse(Club, Organizer, active, assigned))
            };
        });
        Assert.Equal(expected, await Client(handler).CheckAsync(Club, Organizer, "test-token", CancellationToken.None));
    }

    [Theory]
    [InlineData("null")] [InlineData("{}")] [InlineData("not-json")]
    [InlineData("{\"isActive\":true,\"isOrganizer\":true}")]
    public async Task Eligibility_InvalidOrIncompleteResponse_FailsClosed(string payload)
    {
        var handler = new Handler(_ => new(HttpStatusCode.OK) { Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json") });
        Assert.Equal(ClubEligibilityResult.Unavailable, await Client(handler).CheckAsync(Club, Organizer, "token", CancellationToken.None));
    }

    [Fact]
    public async Task Eligibility_MismatchedIdentity_FailsClosed()
    {
        var handler = new Handler(_ => new(HttpStatusCode.OK) { Content = JsonContent.Create(new { clubId = Guid.NewGuid(), organizerId = Organizer, isActive = true, isOrganizer = true }) });
        Assert.Equal(ClubEligibilityResult.Unavailable, await Client(handler).CheckAsync(Club, Organizer, "token", CancellationToken.None));
    }

    [Theory]
    [InlineData(404, ClubEligibilityResult.ClubNotFound)]
    [InlineData(401, ClubEligibilityResult.Unavailable)] [InlineData(403, ClubEligibilityResult.Unavailable)]
    [InlineData(500, ClubEligibilityResult.Unavailable)] [InlineData(302, ClubEligibilityResult.Unavailable)]
    public async Task Eligibility_NonsuccessStatus_RejectsWithoutSuccessfulFallback(int status, ClubEligibilityResult expected)
    {
        var handler = new Handler(_ => new((HttpStatusCode)status));
        Assert.Equal(expected, await Client(handler).CheckAsync(Club, Organizer, "token", CancellationToken.None));
        Assert.Equal(1, handler.Calls);
    }

    [Theory]
    [InlineData(null, "Testing")] [InlineData("http://outside.example.test", "Testing")]
    [InlineData("http://localhost:5101", "Production")] [InlineData("https://user:password@example.test", "Testing")]
    [InlineData("https://example.test?query=value", "Testing")] [InlineData("https://example.test#fragment", "Testing")]
    public async Task Eligibility_MissingOrUnsafeBaseUrl_DoesNotSendToken(string? url, string environment)
    {
        var handler = new Handler(_ => throw new InvalidOperationException("Must not send"));
        Assert.Equal(ClubEligibilityResult.Unavailable, await Client(handler, url, environment).CheckAsync(Club, Organizer, "token", CancellationToken.None));
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task Eligibility_NetworkAndTimeoutFailure_FailsClosedButCallerCancellationPropagates()
    {
        var network = new Handler(_ => throw new HttpRequestException("offline"));
        Assert.Equal(ClubEligibilityResult.Unavailable, await Client(network).CheckAsync(Club, Organizer, "token", CancellationToken.None));
        var timeout = new Handler(_ => throw new TaskCanceledException("timeout"));
        Assert.Equal(ClubEligibilityResult.Unavailable, await Client(timeout).CheckAsync(Club, Organizer, "token", CancellationToken.None));
        using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Client(timeout).CheckAsync(Club, Organizer, "token", cancellation.Token));
    }

    private static HttpClubEligibilityClient Client(Handler handler, string? url = "https://clubs.example.test", string environment = "Testing") =>
        new(new HttpClient(handler), new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Services:Clubs:BaseUrl"] = url }).Build(), new EnvironmentStub { EnvironmentName = environment });
    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> response) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) { Calls++; return Task.FromResult(response(request)); }
    }
    private sealed class EnvironmentStub : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing"; public string ApplicationName { get; set; } = "Tests";
        public string ContentRootPath { get; set; } = "."; public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
