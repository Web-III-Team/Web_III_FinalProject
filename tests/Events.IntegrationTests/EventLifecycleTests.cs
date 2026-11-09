using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Events.Api.Application;
using Events.Api.Contracts;
using Events.Api.Integration;
using Events.Data.Repositories;
using Events.Domain.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Events.IntegrationTests;

public sealed class EventLifecycleTests(SecurityFactory factory):IClassFixture<SecurityFactory>
{
    [Fact]
    public async Task Lifecycle_PublishReadCancelRepeat_PreservesRevisionAndPrivacy()
    {
        var repo=new LifecycleRepository();var item=repo.Seed();var eligibility=new Eligibility();
        using var host=Host(repo,eligibility);using var owner=Client(host);
        using var published=await owner.PostAsJsonAsync($"/events/{item.Id}/publish",new{version=1});
        Assert.Equal(HttpStatusCode.OK,published.StatusCode);Assert.Equal("published",(await Json(published)).GetProperty("status").GetString());
        Assert.Equal(1,eligibility.Calls);Assert.Equal(item.ClubId,eligibility.Club);Assert.Equal(item.OrganizerId,eligibility.Organizer);
        Assert.Equal(owner.DefaultRequestHeaders.Authorization?.Parameter,eligibility.Token);
        using var student=Client(host,"student",Guid.NewGuid().ToString());
        using var read=await student.GetAsync($"/events/{item.Id}");Assert.Equal(HttpStatusCode.OK,read.StatusCode);
        eligibility.Result=ClubEligibilityResult.Unavailable;
        using var cancelled=await owner.PostAsJsonAsync($"/events/{item.Id}/cancel",new{version=2});
        Assert.Equal(HttpStatusCode.OK,cancelled.StatusCode);var body=await Json(cancelled);Assert.Equal("cancelled",body.GetProperty("status").GetString());Assert.Equal(3,body.GetProperty("version").GetInt64());
        using var repeat=await owner.PostAsJsonAsync($"/events/{item.Id}/cancel",new{version=1});Assert.Equal(HttpStatusCode.OK,repeat.StatusCode);Assert.Equal(3,(await Json(repeat)).GetProperty("version").GetInt64());
        using var denied=await student.GetAsync($"/events/{item.Id}");await Error(denied,403,"event_forbidden");Assert.Equal(1,eligibility.Calls);Assert.Equal(2,repo.Writes);
        using var republish=await owner.PostAsJsonAsync($"/events/{item.Id}/publish",new{version=3});await Error(republish,409,"event_not_draft");
        using var edit=await owner.PutAsJsonAsync($"/events/{item.Id}",new{title="No",startsAt=item.StartsAt,endsAt=item.EndsAt,version=3});await Error(edit,409,"event_not_draft");
    }
    [Theory]
    [InlineData("publish")] [InlineData("cancel")]
    public async Task Actions_MissingOrInsufficientRole_DeniesBeforeWriting(string action)
    {
        var repo=new LifecycleRepository();var item=repo.Seed();using var host=Host(repo,new Eligibility());
        using var anonymous=host.CreateClient();using var noToken=await anonymous.PostAsJsonAsync($"/events/{item.Id}/{action}",new{version=1});Assert.Equal(HttpStatusCode.Unauthorized,noToken.StatusCode);
        using var student=Client(host,"student");using var wrongRole=await student.PostAsJsonAsync($"/events/{item.Id}/{action}",new{version=1});Assert.Equal(HttpStatusCode.Forbidden,wrongRole.StatusCode);Assert.Equal(0,repo.Writes);
    }
    [Theory]
    [InlineData("publish","organizer")] [InlineData("publish","staff")] [InlineData("cancel","organizer")] [InlineData("cancel","staff")]
    public async Task Actions_OtherOwner_DeniedEvenForStaff(string action,string role)
    {
        var repo=new LifecycleRepository();var item=repo.Seed();var eligibility=new Eligibility();using var host=Host(repo,eligibility);using var client=Client(host,role,Guid.NewGuid().ToString());
        using var response=await client.PostAsJsonAsync($"/events/{item.Id}/{action}",new{version=1});await Error(response,403,"event_forbidden");Assert.Equal(0,repo.Writes);Assert.Equal(0,eligibility.Calls);
    }
    [Theory]
    [InlineData("publish",null)] [InlineData("publish",0L)] [InlineData("publish",-1L)] [InlineData("publish",long.MaxValue)]
    [InlineData("cancel",null)] [InlineData("cancel",0L)] [InlineData("cancel",-1L)] [InlineData("cancel",long.MaxValue)]
    public async Task Actions_InvalidVersion_Returns400(string action,long? version)
    {
        using var host=Host(new LifecycleRepository(),new Eligibility());using var client=Client(host);
        using var response=await client.PostAsJsonAsync($"/events/{Guid.NewGuid()}/{action}",new{version});await Error(response,400,"invalid_event_version");
    }
    [Theory]
    [InlineData("publish","bad")] [InlineData("cancel","bad")] [InlineData("publish","00000000-0000-0000-0000-000000000000")] [InlineData("cancel","00000000-0000-0000-0000-000000000000")]
    public async Task Actions_InvalidId_Returns400(string action,string id)
    {using var host=Host(new LifecycleRepository(),new Eligibility());using var client=Client(host);using var response=await client.PostAsJsonAsync($"/events/{id}/{action}",new{version=1});await Error(response,400,"invalid_event_id");}
    [Theory]
    [InlineData("publish")] [InlineData("cancel")]
    public async Task Actions_MissingEvent_Returns404(string action)
    {using var host=Host(new LifecycleRepository(),new Eligibility());using var client=Client(host);using var response=await client.PostAsJsonAsync($"/events/{Guid.NewGuid()}/{action}",new{version=1});await Error(response,404,"event_not_found");}
    [Theory]
    [InlineData(ClubEligibilityResult.Unavailable,503,"dependency_unavailable")]
    [InlineData(ClubEligibilityResult.ClubNotFound,404,"club_not_found")]
    [InlineData(ClubEligibilityResult.Inactive,409,"club_inactive")]
    [InlineData(ClubEligibilityResult.NotOrganizer,409,"organizer_not_assigned")]
    public async Task Publish_RecheckDenied_DoesNotChangeStoredDraft(ClubEligibilityResult result,int status,string code)
    {
        var repo=new LifecycleRepository();var item=repo.Seed();using var host=Host(repo,new Eligibility{Result=result});using var client=Client(host);
        using var response=await client.PostAsJsonAsync($"/events/{item.Id}/publish",new{version=1});await Error(response,status,code);var saved=await repo.GetAsync(item.Id,CancellationToken.None);Assert.Equal(EventStatus.Draft,saved!.Status);Assert.Equal(1,saved.Version);Assert.Equal(0,repo.Writes);
    }
    [Fact]
    public async Task Cancel_ConcurrentRequests_BothSucceedWithOneRevisionIncrement()
    {
        var repo=new LifecycleRepository();var item=repo.Seed();var eligibility=new Eligibility{Result=ClubEligibilityResult.Unavailable};using var host=Host(repo,eligibility);using var client=Client(host);
        var responses=await Task.WhenAll(Enumerable.Range(0,2).Select(_=>client.PostAsJsonAsync($"/events/{item.Id}/cancel",new{version=1})));
        try{Assert.All(responses,r=>Assert.Equal(HttpStatusCode.OK,r.StatusCode));Assert.Equal(1,repo.Writes);Assert.Equal(2,(await repo.GetAsync(item.Id,CancellationToken.None))!.Version);Assert.Equal(0,eligibility.Calls);}finally{foreach(var response in responses)response.Dispose();}
    }
    [Theory]
    [InlineData("publish")] [InlineData("cancel")]
    public async Task Actions_StaleRevision_Return409WithoutEligibility(string action)
    {
        var repo=new LifecycleRepository();var item=repo.Seed();var eligibility=new Eligibility();using var host=Host(repo,eligibility);using var client=Client(host);
        using var response=await client.PostAsJsonAsync($"/events/{item.Id}/{action}",new{version=2});await Error(response,409,"event_conflict");Assert.Equal(0,repo.Writes);Assert.Equal(0,eligibility.Calls);
    }
    [Theory]
    [InlineData("publish")] [InlineData("cancel")]
    public async Task Actions_EditRace_OnlyOneSaveWins(string action)
    {
        var repo=new LifecycleRepository();var item=repo.Seed();using var host=Host(repo,new Eligibility());using var client=Client(host);
        var responses=await Task.WhenAll(client.PostAsJsonAsync($"/events/{item.Id}/{action}",new{version=1}),client.PutAsJsonAsync($"/events/{item.Id}",new{title="Edit",startsAt=item.StartsAt,endsAt=item.EndsAt,version=1}));
        try{Assert.Equal(1,responses.Count(r=>r.StatusCode==HttpStatusCode.OK));Assert.Equal(1,responses.Count(r=>r.StatusCode==HttpStatusCode.Conflict));Assert.Equal(1,repo.Writes);}finally{foreach(var response in responses)response.Dispose();}
    }
    [Fact]
    public async Task Actions_ExpectedStorageFailureIsSafe_UnrelatedDefectsPropagate()
    {
        var repo=new LifecycleRepository{Failure=new EventStorageUnavailableException("secret")};using var host=Host(repo,new Eligibility());using var client=Client(host);
        using var response=await client.PostAsJsonAsync($"/events/{Guid.NewGuid()}/cancel",new{version=1});await Error(response,503,"storage_unavailable");Assert.DoesNotContain("secret",await response.Content.ReadAsStringAsync());
        repo.Failure=new InvalidOperationException("defect");var error=await Assert.ThrowsAsync<InvalidOperationException>(()=>client.PostAsJsonAsync($"/events/{Guid.NewGuid()}/publish",new{version=1}));Assert.Equal("defect",error.Message);
    }
    [Fact]
    public async Task Service_PreCancelledActions_DoNotResolveStorage()
    {
        var resolved=false;var service=new EventService(()=>{resolved=true;return new LifecycleRepository();},new Eligibility());
        var actor=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim("sub",TestTokens.Subject),new Claim("user_role","organizer")},"test"));using var cancelled=new CancellationTokenSource();cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>service.PublishAsync(Guid.NewGuid().ToString(),new EventTransitionRequest(1),actor,"token",cancelled.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>service.CancelAsync(Guid.NewGuid().ToString(),new EventTransitionRequest(1),actor,cancelled.Token));Assert.False(resolved);
    }
    [Fact]
    public async Task PublishAndCancel_SameRevision_OnlyOneTransitionWins()
    {
        var repo=new LifecycleRepository();var item=repo.Seed();using var host=Host(repo,new Eligibility());using var client=Client(host);
        var responses=await Task.WhenAll(client.PostAsJsonAsync($"/events/{item.Id}/publish",new{version=1}),client.PostAsJsonAsync($"/events/{item.Id}/cancel",new{version=1}));
        try{Assert.Equal(1,responses.Count(r=>r.StatusCode==HttpStatusCode.OK));Assert.Equal(1,responses.Count(r=>r.StatusCode==HttpStatusCode.Conflict));Assert.Equal(1,repo.Writes);Assert.Equal(2,(await repo.GetAsync(item.Id,CancellationToken.None))!.Version);}finally{foreach(var response in responses)response.Dispose();}
    }
    [Fact]
    public async Task Publish_CallerCancelledDuringEligibility_PropagatesWithoutTransition()
    {
        var repo=new LifecycleRepository();var item=repo.Seed();using var cancellation=new CancellationTokenSource();
        var service=new EventService(()=>repo,new CancelDuringEligibility(cancellation));
        var actor=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim("sub",TestTokens.Subject),new Claim("user_role","organizer")},"test"));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>service.PublishAsync(item.Id.ToString(),new EventTransitionRequest(1),actor,"token",cancellation.Token));
        Assert.Equal(0,repo.Writes);Assert.Equal(EventStatus.Draft,(await repo.GetAsync(item.Id,CancellationToken.None))!.Status);
    }
    private sealed class CancelDuringEligibility(CancellationTokenSource cancellation):IClubEligibilityClient
    {
        public Task<ClubEligibilityResult> CheckAsync(Guid clubId,Guid organizerId,string bearerToken,CancellationToken ct){cancellation.Cancel();return Task.FromResult(ClubEligibilityResult.Eligible);}
    }
    private WebApplicationFactory<Events.Api.Program> Host(IEventRepository repo,IClubEligibilityClient eligibility)=>factory.WithWebHostBuilder(builder=>builder.ConfigureTestServices(services=>{services.RemoveAll<IEventRepository>();services.AddSingleton(repo);services.RemoveAll<IClubEligibilityClient>();services.AddSingleton(eligibility);}));
    private HttpClient Client(WebApplicationFactory<Events.Api.Program> host,string role="organizer",string subject=TestTokens.Subject){var client=host.CreateClient();client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",factory.Tokens.Create(role:role,subject:subject));return client;}
    private static async Task<JsonElement> Json(HttpResponseMessage response){using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync());return json.RootElement.Clone();}
    private static async Task Error(HttpResponseMessage response,int status,string code){Assert.Equal(status,(int)response.StatusCode);var body=await Json(response);Assert.Equal(code,body.GetProperty("code").GetString());Assert.Equal(status,body.GetProperty("status").GetInt32());Assert.Equal(3,body.EnumerateObject().Count());}
    private sealed class Eligibility:IClubEligibilityClient
    {
        public ClubEligibilityResult Result{get;set;}=ClubEligibilityResult.Eligible;public int Calls{get;private set;}public Guid Club{get;private set;}public Guid Organizer{get;private set;}public string Token{get;private set;}="";
        public Task<ClubEligibilityResult> CheckAsync(Guid clubId,Guid organizerId,string bearerToken,CancellationToken ct){ct.ThrowIfCancellationRequested();Calls++;Club=clubId;Organizer=organizerId;Token=bearerToken;return Task.FromResult(Result);}
    }
}
