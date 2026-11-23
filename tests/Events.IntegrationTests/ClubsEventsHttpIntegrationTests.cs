using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Clubs.Data.Repositories;
using Clubs.Domain.Entities;
using Events.Api.Integration;
using Events.Data.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Events.IntegrationTests;

public sealed class ClubsEventsHttpIntegrationTests(SecurityFactory factory):IClassFixture<SecurityFactory>
{
    [Fact]
    public async Task Publish_RealClubsHttpContract_RechecksDeactivationAndForwardsValidatedToken()
    {
        var clubsRepo=new ClubRepository();
        using var clubs=new WebApplicationFactory<Clubs.Api.Program>().WithWebHostBuilder(builder=>
        {
            builder.UseEnvironment("Testing");builder.ConfigureLogging(logging=>logging.ClearProviders());
            builder.ConfigureAppConfiguration((_,config)=>config.AddInMemoryCollection(new Dictionary<string,string?>
            { ["Auth:Authority"]=TestTokens.Issuer,["Auth:Audience"]=TestTokens.Audience,["ConnectionStrings:ClubsDb"]=null }));
            builder.ConfigureTestServices(services=>
            {
                services.RemoveAll<IClubRepository>();services.AddSingleton<IClubRepository>(clubsRepo);
                services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme,options=>
                {
                    var metadata=new OpenIdConnectConfiguration{Issuer=TestTokens.Issuer};metadata.SigningKeys.Add(factory.Tokens.Key);
                    options.ConfigurationManager=new StaticConfigurationManager<OpenIdConnectConfiguration>(metadata);
                });
            });
        });
        using var staff=clubs.CreateClient();staff.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",factory.Tokens.Create(role:"staff"));
        var eventsRepo=new LifecycleRepository();
        using var events = EventsHost(eventsRepo, () => clubs.Server.CreateHandler(), "http://localhost");
        using var organizer=events.CreateClient();organizer.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",factory.Tokens.Create(role:"organizer"));
        var start=new DateTimeOffset(2026,12,1,12,0,0,TimeSpan.Zero);
        using var created=await organizer.PostAsJsonAsync("/events",new{clubId=clubsRepo.Club.Id,organizerId=TestTokens.Subject,title="Real contract",startsAt=start,endsAt=start.AddHours(1)});
        Assert.Equal(HttpStatusCode.Created,created.StatusCode);
        using var json=JsonDocument.Parse(await created.Content.ReadAsStringAsync());var id=json.RootElement.GetProperty("id").GetGuid();
        using var deactivate=await staff.PatchAsJsonAsync($"/clubs/{clubsRepo.Club.Id}/status",new{isActive=false});Assert.Equal(HttpStatusCode.OK,deactivate.StatusCode);
        using var denied=await organizer.PostAsJsonAsync($"/events/{id}/publish",new{version=1});Assert.Equal(HttpStatusCode.Conflict,denied.StatusCode);
        using var deniedJson=JsonDocument.Parse(await denied.Content.ReadAsStringAsync());Assert.Equal("club_inactive",deniedJson.RootElement.GetProperty("code").GetString());
        Assert.Equal(1,eventsRepo.Writes);
        using var activate=await staff.PatchAsJsonAsync($"/clubs/{clubsRepo.Club.Id}/status",new{isActive=true});Assert.Equal(HttpStatusCode.OK,activate.StatusCode);
        using var published=await organizer.PostAsJsonAsync($"/events/{id}/publish",new{version=1});Assert.Equal(HttpStatusCode.OK,published.StatusCode);
        using var result=JsonDocument.Parse(await published.Content.ReadAsStringAsync());Assert.Equal("published",result.RootElement.GetProperty("status").GetString());
        Assert.Equal(2,eventsRepo.Writes);Assert.Equal(3,clubsRepo.EligibilityCalls);
    }

    [Theory]
    [InlineData(TransportFailure.Connection)]
    [InlineData(TransportFailure.Timeout)]
    [InlineData(TransportFailure.InvalidData)]
    public async Task Publish_ClubDependencyFailure_ReturnsSafe503WithoutChangingDraft(TransportFailure failure)
    {
        const string clubsBaseUrl = "https://clubs.example.test";
        var repository = new LifecycleRepository();
        var draft = repository.Seed();
        var handler = new ClubFailureHandler(failure, draft.ClubId, draft.OrganizerId);
        using var events = EventsHost(repository, () => handler, clubsBaseUrl, TimeSpan.FromMilliseconds(100));
        using var organizer = events.CreateClient();
        organizer.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", factory.Tokens.Create(role: "organizer"));

        using var response = await organizer.PostAsJsonAsync($"/events/{draft.Id}/publish", new { version = draft.Version });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(raw);
        var error = json.RootElement;
        Assert.Equal(3, error.EnumerateObject().Count());
        Assert.Equal(503, error.GetProperty("status").GetInt32());
        Assert.Equal("Club Registry is unavailable", error.GetProperty("title").GetString());
        Assert.Equal("dependency_unavailable", error.GetProperty("code").GetString());
        Assert.DoesNotContain(clubsBaseUrl, raw, StringComparison.Ordinal);
        Assert.DoesNotContain(ClubFailureHandler.InternalDiagnostic, raw, StringComparison.Ordinal);
        Assert.Equal(1, handler.Calls);
        Assert.Equal(0, repository.Writes);
        var saved = await repository.GetAsync(draft.Id, CancellationToken.None);
        Assert.NotNull(saved);
        Assert.Equal(draft.Status, saved.Status);
        Assert.Equal(draft.Version, saved.Version);
    }

    private WebApplicationFactory<Events.Api.Program> EventsHost(
        LifecycleRepository repository,
        Func<HttpMessageHandler> createHandler,
        string clubsBaseUrl,
        TimeSpan? timeout = null) =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["Services:Clubs:BaseUrl"] = clubsBaseUrl }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IEventRepository>();
                services.AddSingleton<IEventRepository>(repository);
                var clubsClient = services.AddHttpClient<IClubEligibilityClient, HttpClubEligibilityClient>()
                    .ConfigurePrimaryHttpMessageHandler(createHandler);
                if (timeout is { } duration)
                    clubsClient.ConfigureHttpClient(client => client.Timeout = duration);
            });
        });

    public enum TransportFailure
    {
        Connection,
        Timeout,
        InvalidData
    }

    private sealed class ClubFailureHandler(TransportFailure failure, Guid clubId, Guid organizerId) : HttpMessageHandler
    {
        public const string InternalDiagnostic = "synthetic internal Clubs diagnostic";
        public int Calls { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            switch (failure)
            {
                case TransportFailure.Connection:
                    throw new HttpRequestException(InternalDiagnostic);
                case TransportFailure.Timeout:
                    await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                    throw new InvalidOperationException("The test handler must be cancelled by the HTTP timeout.");
                case TransportFailure.InvalidData:
                    // The IDs match and the club is active, but the required organizer flag is absent.
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = JsonContent.Create(new { clubId, organizerId, isActive = true, diagnostic = InternalDiagnostic })
                    };
                default:
                    throw new ArgumentOutOfRangeException(nameof(failure));
            }
        }
    }

    private sealed class ClubRepository:IClubRepository
    {
        public Club Club{get;}=new(Guid.NewGuid(),"Contract club");public int EligibilityCalls{get;private set;}
        public Task<Club?> GetAsync(Guid id,CancellationToken ct)=>Task.FromResult(id==Club.Id?Club:null);
        public Task<bool> TryAddAsync(Club club,CancellationToken ct)=>throw new NotSupportedException();
        public Task<OrganizerWriteResult> TryAddOrganizerAsync(ClubOrganizer assignment,CancellationToken ct)=>throw new NotSupportedException();
        public Task<Club?> SetActiveAsync(Guid id,bool active,CancellationToken ct){ct.ThrowIfCancellationRequested();if(id!=Club.Id)return Task.FromResult<Club?>(null);Club.SetActive(active);return Task.FromResult<Club?>(Club);}
        public Task<ClubEligibility?> GetEligibilityAsync(Guid id,Guid organizer,CancellationToken ct)
        {ct.ThrowIfCancellationRequested();EligibilityCalls++;return Task.FromResult(id==Club.Id?new ClubEligibility(id,organizer,Club.IsActive,organizer==Guid.Parse(TestTokens.Subject)):null);}
    }
}
