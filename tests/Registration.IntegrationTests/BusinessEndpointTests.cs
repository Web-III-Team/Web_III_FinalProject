using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Registration.Api.Contracts;

namespace Registration.IntegrationTests;

public sealed class BusinessEndpointTests(SecurityHost tokens) : IClassFixture<SecurityHost>
{
    [Fact]
    public async Task SetupRequiresManagerAndPublishedEventAndRejectsDuplicate()
    {
        var published = Guid.NewGuid();
        var draft = Guid.NewGuid();
        using var host = Host((id, _) => id == published ? "published" : id == draft ? "draft" : null);
        using var client = host.CreateClient();
        var body = Settings(published, 2);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/registration-events", body)).StatusCode);
        Authorize(client, tokens.Token());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/registration-events", body)).StatusCode);
        Authorize(client, tokens.Token(role: "organizer"));
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/registration-events", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/registration-events", body)).StatusCode);
        var draftResponse = await client.PostAsJsonAsync("/registration-events", Settings(draft, 2));
        Assert.Equal(HttpStatusCode.BadRequest, draftResponse.StatusCode);
        Assert.Equal("event_not_published", await Code(draftResponse));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/registration-events/{draft}")).StatusCode);
    }

    [Fact]
    public async Task DependencyFailureDoesNotCreateSettings()
    {
        using var host = Host((_, _) => throw new HttpRequestException("offline"));
        using var client = host.CreateClient();
        Authorize(client, tokens.Token(role: "staff"));
        var eventId = Guid.NewGuid();
        var response = await client.PostAsJsonAsync("/registration-events", Settings(eventId, 1));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("dependency_unavailable", await Code(response));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/registration-events/{eventId}")).StatusCode);
    }

    [Fact]
    public async Task Signup_NonMemberRole_Returns403AndPreservesCapacity()
    {
        var eventId = Guid.NewGuid();
        using var host = Host((_, _) => "published");
        using var client = host.CreateClient();
        Authorize(client, tokens.Token(role: "organizer"));
        using var configured = await client.PostAsJsonAsync("/registration-events", Settings(eventId, 1));
        Assert.Equal(HttpStatusCode.Created, configured.StatusCode);
        var settings = await configured.Content.ReadFromJsonAsync<RegistrationSettingsResponse>();
        Assert.NotNull(settings);
        Assert.Equal(1, settings.RemainingCapacity);

        var request = new RegisterForEventRequest(eventId);
        Authorize(client, tokens.Token(role: "guest"));
        using var denied = await client.PostAsJsonAsync("/registrations", request);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        Authorize(client, tokens.Token(role: "student"));
        Assert.Equal(settings, await client.GetFromJsonAsync<RegistrationSettingsResponse>($"/registration-events/{eventId}"));
        using var created = await client.PostAsJsonAsync("/registrations", request);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
    }

    [Fact]
    public async Task SignupOwnershipCancellationAndCapacityAreEnforcedOverHttp()
    {
        var eventId = Guid.NewGuid();
        using var host = Host((_, _) => "published");
        using var client = host.CreateClient();
        Authorize(client, tokens.Token(role: "organizer"));
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/registration-events", Settings(eventId, 1))).StatusCode);
        Authorize(client, tokens.Token());
        var created = await client.PostAsJsonAsync("/registrations", new { eventId });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var dto = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        var id = dto.RootElement.GetProperty("id").GetGuid();
        Assert.Equal(Guid.Parse(SecurityHost.Subject), dto.RootElement.GetProperty("studentId").GetGuid());
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/registrations", new { eventId })).StatusCode);
        var other = Guid.NewGuid().ToString();
        Authorize(client, tokens.Token(subject: other));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/registrations/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync($"/registrations/{id}/cancel", null)).StatusCode);
        Assert.Equal("event_full", await Code(await client.PostAsJsonAsync("/registrations", new { eventId })));
        Authorize(client, tokens.Token(role: "staff"));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/registrations/{id}")).StatusCode);
        Authorize(client, tokens.Token());
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/registrations/{id}/cancel", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/registrations/{id}/cancel", null)).StatusCode);
        Authorize(client, tokens.Token(subject: other));
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/registrations", new { eventId })).StatusCode);
    }

    private WebApplicationFactory<Program> Host(Func<Guid, HttpRequestMessage, string?> status) =>
        tokens.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            { ["Registration:UseInMemory"] = "true", ["EventPlanning:BaseUrl"] = "http://localhost:5102" }));
            builder.ConfigureTestServices(services => services.AddHttpClient("EventPlanning")
                .ConfigurePrimaryHttpMessageHandler(() => new EventHandler(status)));
        });
    private static object Settings(Guid eventId, int capacity) => new
    {
        eventId, capacity, opensAt = DateTimeOffset.UtcNow.AddHours(-1), closesAt = DateTimeOffset.UtcNow.AddHours(1)
    };
    private static void Authorize(HttpClient client, string token) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    private static async Task<string> Code(HttpResponseMessage response)
    {
        using var dto = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return dto.RootElement.GetProperty("code").GetString()!;
    }
    private sealed class EventHandler(Func<Guid, HttpRequestMessage, string?> status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var id = Guid.Parse(request.RequestUri!.Segments.Last());
            var value = status(id, request);
            return Task.FromResult(value is null ? new HttpResponseMessage(HttpStatusCode.NotFound) :
                new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { id, status = value }) });
        }
    }
}
