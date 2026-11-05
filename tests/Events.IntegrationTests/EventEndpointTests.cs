using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Events.Api.Application;
using Events.Api.Contracts;
using Events.Api.Integration;
using Events.Data.Repositories;
using Events.Domain.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Configuration;
using System.Security.Claims;

namespace Events.IntegrationTests;

public sealed class EventEndpointTests(SecurityFactory factory) : IClassFixture<SecurityFactory>
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Owner = Guid.Parse(TestTokens.Subject);
    private static object CreateRequest(Guid? organizer = null, string? title = "Workshop") => new
    {
        clubId = Guid.NewGuid(), organizerId = organizer ?? Owner, title,
        description = "Details", startsAt = Start, endsAt = Start.AddHours(1)
    };
    private static object UpdateRequest(long version = 1, string title = "Updated") => new
    { title, description = "Changed", startsAt = Start.AddDays(1), endsAt = Start.AddDays(1).AddHours(1), version };

    [Fact]
    public async Task Create_EligibleOwner_ReturnsDraftLocationAndRoundTrip()
    {
        var repo = new EventRepository(); var eligibility = new EligibilityClient();
        using var host = Host(repo, eligibility); using var client = Client(host);
        using var created = await client.PostAsJsonAsync("/events", CreateRequest());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await Json(created); var id = body.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, id); Assert.Equal("draft", body.GetProperty("status").GetString());
        Assert.Equal(1, body.GetProperty("version").GetInt64()); Assert.Equal(Owner, body.GetProperty("organizerId").GetGuid());
        Assert.Equal($"/events/{id}", created.Headers.Location?.OriginalString);
        Assert.Equal(client.DefaultRequestHeaders.Authorization?.Parameter, eligibility.Bearer);
        Assert.Equal(1, eligibility.Calls); Assert.Equal(1, repo.Writes);
        using var fetched = await client.GetAsync(created.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        Assert.Equal(id, (await Json(fetched)).GetProperty("id").GetGuid());
    }

    [Theory]
    [InlineData("student", 403)] [InlineData(null, 401)]
    public async Task Create_InsufficientIdentity_DoesNotCallDependencies(string? role, int status)
    {
        var repo = new EventRepository(); var eligibility = new EligibilityClient();
        using var host = Host(repo, eligibility); using var client = Client(host, role);
        using var response = await client.PostAsJsonAsync("/events", CreateRequest());
        Assert.Equal(status, (int)response.StatusCode); Assert.Equal(0, repo.Writes); Assert.Equal(0, eligibility.Calls);
    }

    [Theory]
    [InlineData("organizer")] [InlineData("staff")]
    public async Task Create_ForgedOrganizer_Returns403WithoutEligibilityOrWrites(string role)
    {
        var repo = new EventRepository(); var eligibility = new EligibilityClient();
        using var host = Host(repo, eligibility); using var client = Client(host, role);
        using var response = await client.PostAsJsonAsync("/events", CreateRequest(Guid.NewGuid()));
        await Error(response, HttpStatusCode.Forbidden, "event_forbidden");
        Assert.Equal(0, eligibility.Calls); Assert.Equal(0, repo.Writes);
    }

    [Fact]
    public async Task Create_NonUuidSubject_Returns403()
    {
        using var host = Host(new EventRepository(), new EligibilityClient());
        using var client = Client(host, "organizer", "not-a-uuid");
        using var response = await client.PostAsJsonAsync("/events", CreateRequest());
        await Error(response, HttpStatusCode.Forbidden, "invalid_actor_identity");
    }

    [Theory]
    [InlineData(null)] [InlineData("")] [InlineData("bad\0title")]
    public async Task Create_InvalidContent_DoesNotCallEligibilityOrStorage(string? title)
    {
        var repo = new EventRepository(); var eligibility = new EligibilityClient();
        using var host = Host(repo, eligibility); using var client = Client(host);
        using var response = await client.PostAsJsonAsync("/events", CreateRequest(title: title));
        await Error(response, HttpStatusCode.BadRequest, "invalid_event");
        Assert.Equal(0, eligibility.Calls); Assert.Equal(0, repo.Writes);
    }

    [Theory]
    [InlineData(ClubEligibilityResult.Unavailable, 503, "dependency_unavailable")]
    [InlineData(ClubEligibilityResult.ClubNotFound, 404, "club_not_found")]
    [InlineData(ClubEligibilityResult.Inactive, 409, "club_inactive")]
    [InlineData(ClubEligibilityResult.NotOrganizer, 409, "organizer_not_assigned")]
    public async Task Create_IneligibleOrUnavailableClub_DoesNotPersist(ClubEligibilityResult result, int status, string code)
    {
        var repo = new EventRepository(); using var host = Host(repo, new EligibilityClient { Result = result });
        using var client = Client(host); using var response = await client.PostAsJsonAsync("/events", CreateRequest());
        await Error(response, (HttpStatusCode)status, code); Assert.Equal(0, repo.Writes);
    }

    [Theory]
    [InlineData("student")] [InlineData("organizer")]
    public async Task Get_OtherUsersDraft_Returns403(string role)
    {
        var repo = new EventRepository(); var item = repo.Seed();
        using var host = Host(repo, new EligibilityClient()); using var client = Client(host, role, Guid.NewGuid().ToString());
        using var response = await client.GetAsync($"/events/{item.Id}");
        await Error(response, HttpStatusCode.Forbidden, "event_forbidden");
    }

    [Theory]
    [InlineData("staff")] [InlineData("student")]
    public async Task Get_AuthorizedDraftReader_DoesNotCallClubApi(string role)
    {
        var repo = new EventRepository(); var item = repo.Seed(); var eligibility = new EligibilityClient();
        using var host = Host(repo, eligibility); using var client = Client(host, role);
        using var response = await client.GetAsync($"/events/{item.Id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode); Assert.Equal(0, eligibility.Calls);
    }

    [Fact]
    public async Task Get_PublishedEvent_AllReadRolesCanAccess()
    {
        var repo = new EventRepository(); var item = repo.Seed(published: true);
        using var host = Host(repo, new EligibilityClient()); using var client = Client(host, "student", Guid.NewGuid().ToString());
        using var response = await client.GetAsync($"/events/{item.Id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Get_StaffInspectingOtherOwnersDraft_Returns200()
    {
        var repo = new EventRepository(); var item = repo.Seed(); using var host = Host(repo,new EligibilityClient());
        using var client = Client(host,"staff",Guid.NewGuid().ToString()); using var response = await client.GetAsync($"/events/{item.Id}");
        Assert.Equal(HttpStatusCode.OK,response.StatusCode);
    }

    [Theory]
    [InlineData("bad",TestTokens.Subject,"invalid_club_id")]
    [InlineData("00000000-0000-0000-0000-000000000000",TestTokens.Subject,"invalid_club_id")]
    [InlineData("11111111-1111-4111-8111-111111111111","bad","invalid_organizer_id")]
    public async Task Create_InvalidReferences_Returns400BeforeDependencies(string clubId,string organizerId,string code)
    {
        var repo = new EventRepository(); var eligibility = new EligibilityClient(); using var host=Host(repo,eligibility); using var client=Client(host);
        using var response=await client.PostAsJsonAsync("/events",new {clubId,organizerId,title="Title",startsAt=Start,endsAt=Start.AddHours(1)});
        await Error(response,HttpStatusCode.BadRequest,code); Assert.Equal(0,eligibility.Calls); Assert.Equal(0,repo.Writes);
    }

    [Theory]
    [InlineData("bad")] [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Get_InvalidId_Returns400(string id)
    {
        using var host = Host(new EventRepository(), new EligibilityClient()); using var client = Client(host);
        using var response = await client.GetAsync($"/events/{id}"); await Error(response, HttpStatusCode.BadRequest, "invalid_event_id");
    }

    [Fact]
    public async Task Get_UnknownEvent_Returns404()
    {
        using var host = Host(new EventRepository(), new EligibilityClient()); using var client = Client(host);
        using var response = await client.GetAsync($"/events/{Guid.NewGuid()}"); await Error(response, HttpStatusCode.NotFound, "event_not_found");
    }

    [Fact]
    public async Task Update_OwnDraft_AdvancesVersionWithoutChangingOwnershipOrCallingClub()
    {
        var repo = new EventRepository(); var item = repo.Seed(); var eligibility = new EligibilityClient();
        using var host = Host(repo, eligibility); using var client = Client(host);
        using var response = await client.PutAsJsonAsync($"/events/{item.Id}", UpdateRequest());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode); var body = await Json(response);
        Assert.Equal(2, body.GetProperty("version").GetInt64()); Assert.Equal("Updated", body.GetProperty("title").GetString());
        Assert.Equal(item.ClubId, body.GetProperty("clubId").GetGuid()); Assert.Equal(Owner, body.GetProperty("organizerId").GetGuid());
        Assert.Equal(0, eligibility.Calls);
    }

    [Theory]
    [InlineData("organizer")] [InlineData("staff")]
    public async Task Update_OtherOwnersDraft_Returns403EvenForStaff(string role)
    {
        var repo = new EventRepository(); var item = repo.Seed();
        using var host = Host(repo, new EligibilityClient()); using var client = Client(host, role, Guid.NewGuid().ToString());
        using var response = await client.PutAsJsonAsync($"/events/{item.Id}", UpdateRequest());
        await Error(response, HttpStatusCode.Forbidden, "event_forbidden"); Assert.Equal(0, repo.Writes);
    }

    [Fact]
    public async Task Update_StaleVersion_Returns409()
    {
        var repo = new EventRepository(); var item = repo.Seed(); using var host = Host(repo, new EligibilityClient()); using var client = Client(host);
        using var first = await client.PutAsJsonAsync($"/events/{item.Id}", UpdateRequest()); Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        using var stale = await client.PutAsJsonAsync($"/events/{item.Id}", UpdateRequest()); await Error(stale, HttpStatusCode.Conflict, "event_conflict");
    }

    [Fact]
    public async Task Update_ConcurrentSameVersion_OnlyOneSucceeds()
    {
        var repo = new EventRepository(); var item = repo.Seed(); using var host = Host(repo, new EligibilityClient()); using var client = Client(host);
        var responses = await Task.WhenAll(Enumerable.Range(0, 2).Select(i => client.PutAsJsonAsync($"/events/{item.Id}", UpdateRequest(title: $"Change {i}"))));
        try { Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK)); Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict)); }
        finally { foreach (var response in responses) response.Dispose(); }
    }

    [Fact]
    public async Task Update_PublishedEvent_Returns409()
    {
        var repo = new EventRepository(); var item = repo.Seed(published: true); using var host = Host(repo, new EligibilityClient()); using var client = Client(host);
        using var response = await client.PutAsJsonAsync($"/events/{item.Id}", UpdateRequest(item.Version));
        await Error(response, HttpStatusCode.Conflict, "event_not_draft"); Assert.Equal(0, repo.Writes);
    }

    [Fact]
    public async Task Create_StorageUnavailable_ReturnsSafe503()
    {
        using var host = Host(new EventRepository { Failure = new EventStorageUnavailableException("secret detail") }, new EligibilityClient()); using var client = Client(host);
        using var response = await client.PostAsJsonAsync("/events", CreateRequest()); await Error(response, HttpStatusCode.ServiceUnavailable, "storage_unavailable");
        Assert.DoesNotContain("secret", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("Disable")] [InlineData("Require")] [InlineData("VerifyCA")]
    public async Task Create_ProductionWithoutValidatedTls_Returns503BeforeDatabase(string sslMode)
    {
        using var host = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string,string?>
            { ["ConnectionStrings:EventsDb"] = $"Host=localhost;Database=configuration_only;Username=unused;SSL Mode={sslMode}" }));
            builder.ConfigureTestServices(services => { services.RemoveAll<IClubEligibilityClient>(); services.AddSingleton<IClubEligibilityClient>(new EligibilityClient()); });
        });
        using var client = Client(host); using var response = await client.PostAsJsonAsync("/events",CreateRequest());
        await Error(response,HttpStatusCode.ServiceUnavailable,"storage_unavailable");
        using var scope = host.Services.CreateScope();
        var failure = Assert.Throws<EventStorageUnavailableException>(() => scope.ServiceProvider.GetRequiredService<IEventRepository>());
        Assert.Contains("TLS",failure.Message);
    }

    [Fact]
    public async Task BusinessRoutes_Anonymous_AllReturn401()
    {
        using var host = Host(new EventRepository(),new EligibilityClient()); using var client = Client(host,null);
        using var create = await client.PostAsJsonAsync("/events",CreateRequest());
        using var read = await client.GetAsync($"/events/{Guid.NewGuid()}");
        using var update = await client.PutAsJsonAsync($"/events/{Guid.NewGuid()}",UpdateRequest());
        Assert.Equal(HttpStatusCode.Unauthorized,create.StatusCode); Assert.Equal(HttpStatusCode.Unauthorized,read.StatusCode); Assert.Equal(HttpStatusCode.Unauthorized,update.StatusCode);
    }

    [Fact]
    public async Task Update_MissingVersion_Returns400WithoutWrite()
    {
        var repo = new EventRepository(); var item = repo.Seed(); using var host = Host(repo,new EligibilityClient()); using var client = Client(host);
        using var response = await client.PutAsJsonAsync($"/events/{item.Id}",new { title="Title",startsAt=Start,endsAt=Start.AddHours(1) });
        await Error(response,HttpStatusCode.BadRequest,"invalid_event_version"); Assert.Equal(0,repo.Writes);
    }

    [Fact]
    public async Task Create_UnrelatedDefect_IsNotMaskedAsStorageOutage()
    {
        using var host = Host(new EventRepository { Failure=new InvalidOperationException("test defect") },new EligibilityClient()); using var client=Client(host);
        var error=await Assert.ThrowsAsync<InvalidOperationException>(()=>client.PostAsJsonAsync("/events",CreateRequest())); Assert.Equal("test defect",error.Message);
    }

    [Fact]
    public async Task Service_PreCancelledRequests_PropagateBeforeResolvingStorage()
    {
        var resolved=false; var eligibility=new EligibilityClient();
        var service=new EventService(()=>{resolved=true;return new EventRepository();},eligibility);
        var actor=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim("sub",TestTokens.Subject),new Claim("user_role","organizer")},"test"));
        using var cancellation=new CancellationTokenSource(); cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>service.CreateAsync(new CreateEventRequest(Guid.NewGuid().ToString(),TestTokens.Subject,"Title",null,Start,Start.AddHours(1)),actor,"token",cancellation.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>service.GetAsync(Guid.NewGuid().ToString(),actor,cancellation.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>service.UpdateAsync(Guid.NewGuid().ToString(),new UpdateEventRequest("Title",null,Start,Start.AddHours(1),1),actor,cancellation.Token));
        Assert.False(resolved); Assert.Equal(0,eligibility.Calls);
    }

    private WebApplicationFactory<Events.Api.Program> Host(IEventRepository repo, IClubEligibilityClient eligibility) => factory.WithWebHostBuilder(builder =>
        builder.ConfigureTestServices(services => { services.RemoveAll<IEventRepository>(); services.AddSingleton(repo); services.RemoveAll<IClubEligibilityClient>(); services.AddSingleton(eligibility); }));
    private HttpClient Client(WebApplicationFactory<Events.Api.Program> host, string? role = "organizer", string subject = TestTokens.Subject)
    {
        var client = host.CreateClient(); if (role is not null) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", factory.Tokens.Create(role: role, subject: subject)); return client;
    }
    private static async Task<JsonElement> Json(HttpResponseMessage response) { using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()); return json.RootElement.Clone(); }
    private static async Task Error(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode); var json = await Json(response); Assert.Equal((int)status, json.GetProperty("status").GetInt32()); Assert.Equal(code, json.GetProperty("code").GetString()); Assert.Equal(3, json.EnumerateObject().Count());
    }
    private sealed class EligibilityClient : IClubEligibilityClient
    {
        public ClubEligibilityResult Result { get; init; } = ClubEligibilityResult.Eligible;
        public int Calls { get; private set; } public string Bearer { get; private set; } = "";
        public Task<ClubEligibilityResult> CheckAsync(Guid clubId, Guid organizerId, string bearerToken, CancellationToken ct) { ct.ThrowIfCancellationRequested(); Calls++; Bearer = bearerToken; return Task.FromResult(Result); }
    }
    private sealed class EventRepository : IEventRepository
    {
        public Task<bool> TryTransitionAsync(PlannedEvent updated, EventStatus expectedStatus, long expectedVersion, CancellationToken ct) => throw new NotSupportedException("Lifecycle operations use their isolated test repository.");
        private readonly object gate = new(); private readonly Dictionary<Guid, PlannedEvent> events = new();
        public Exception? Failure { get; init; } public int Writes { get; private set; }
        public PlannedEvent Seed(bool published = false) { var item = new PlannedEvent(Guid.NewGuid(), Guid.NewGuid(), Owner, "Workshop", "Details", Start, Start.AddHours(1)); if (published) item.Publish(); lock(gate) events[item.Id] = Clone(item); return item; }
        public Task<PlannedEvent?> GetAsync(Guid id, CancellationToken ct) { ct.ThrowIfCancellationRequested(); if(Failure is not null) throw Failure; lock(gate) return Task.FromResult(events.TryGetValue(id,out var item) ? Clone(item) : null); }
        public Task AddAsync(PlannedEvent item, CancellationToken ct) { ct.ThrowIfCancellationRequested(); if(Failure is not null) throw Failure; lock(gate) { events.Add(item.Id, Clone(item)); Writes++; } return Task.CompletedTask; }
        public Task<bool> TryUpdateDraftAsync(PlannedEvent updated, long expectedVersion, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested(); if(Failure is not null) throw Failure;
            lock(gate) { if(!events.TryGetValue(updated.Id,out var current) || current.Version != expectedVersion || current.Status != EventStatus.Draft || current.OrganizerId != updated.OrganizerId) return Task.FromResult(false); events[updated.Id] = Clone(updated); Writes++; return Task.FromResult(true); }
        }
        private static PlannedEvent Clone(PlannedEvent item)
        {
            var copy = new PlannedEvent(item.Id,item.ClubId,item.OrganizerId,item.Title,item.Description,item.StartsAt,item.EndsAt);
            var draftVersion = item.Status == EventStatus.Published ? item.Version - 1 : item.Version;
            while(copy.Version < draftVersion) copy.EditDraft(item.Title,item.Description,item.StartsAt,item.EndsAt);
            if(item.Status == EventStatus.Published) copy.Publish(); return copy;
        }
    }
}
