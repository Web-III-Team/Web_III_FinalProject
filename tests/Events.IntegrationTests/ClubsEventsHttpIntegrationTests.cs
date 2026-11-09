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
        using var events=factory.WithWebHostBuilder(builder=>
        {
            builder.ConfigureAppConfiguration((_,config)=>config.AddInMemoryCollection(new Dictionary<string,string?>{["Services:Clubs:BaseUrl"]="http://localhost"}));
            builder.ConfigureTestServices(services=>
            {
                services.RemoveAll<IEventRepository>();services.AddSingleton<IEventRepository>(eventsRepo);
                // Only the transport is replaced. The production adapter calls the real Clubs routes and JWT handler.
                services.AddHttpClient<IClubEligibilityClient,HttpClubEligibilityClient>()
                    .ConfigurePrimaryHttpMessageHandler(()=>clubs.Server.CreateHandler());
            });
        });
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
