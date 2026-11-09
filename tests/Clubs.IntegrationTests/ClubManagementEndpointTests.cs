using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Clubs.Data.Repositories;
using Clubs.Api.Application;
using Clubs.Domain.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clubs.IntegrationTests;

public sealed class ClubManagementEndpointTests(SecurityFactory factory) : IClassFixture<SecurityFactory>
{
    [Fact]
    public async Task Management_StaffAssignsAndChangesStatus_EligibilityRetainsMembership()
    {
        var repository = new ManagementRepository();
        var club = repository.Seed();
        var organizer = Guid.NewGuid();
        using var host = Host(repository);
        using var staff = Client(host, "staff");
        using var assigned = await staff.PostAsJsonAsync($"/clubs/{club.Id}/organizers", new { organizerId = organizer });
        Assert.Equal(HttpStatusCode.OK, assigned.StatusCode);
        var assignment = await Json(assigned);
        Assert.Equal(club.Id, assignment.GetProperty("clubId").GetGuid());
        Assert.Equal(organizer, assignment.GetProperty("organizerId").GetGuid());
        Assert.Equal(2, assignment.EnumerateObject().Count());
        foreach (var active in new[] { false, false, true, true })
        {
            using var status = await staff.PatchAsJsonAsync($"/clubs/{club.Id}/status", new { isActive = active });
            Assert.Equal(HttpStatusCode.OK, status.StatusCode);
            Assert.Equal(active, (await Json(status)).GetProperty("isActive").GetBoolean());
            foreach (var role in new[] { "student", "organizer", "staff" })
            {
                using var reader = Client(host, role);
                using var eligibility = await reader.GetAsync($"/clubs/{club.Id}/organizers/{organizer}/eligibility");
                Assert.Equal(HttpStatusCode.OK, eligibility.StatusCode);
                var body = await Json(eligibility);
                Assert.Equal(4, body.EnumerateObject().Count());
                Assert.Equal(club.Id, body.GetProperty("clubId").GetGuid());
                Assert.Equal(organizer, body.GetProperty("organizerId").GetGuid());
                Assert.Equal(active, body.GetProperty("isActive").GetBoolean());
                Assert.True(body.GetProperty("isOrganizer").GetBoolean());
            }
        }
    }

    [Fact]
    public async Task Assign_InactiveClub_AcceptsStaffAssignment()
    {
        var repository = new ManagementRepository();
        var club = repository.Seed();
        club.SetActive(false);
        using var host = Host(repository);
        using var client = Client(host, "staff");
        var organizer = Guid.NewGuid();
        using var response = await client.PostAsJsonAsync($"/clubs/{club.Id}/organizers", new { organizerId = organizer });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var eligibility = await client.GetAsync($"/clubs/{club.Id}/organizers/{organizer}/eligibility");
        var body = await Json(eligibility);
        Assert.False(body.GetProperty("isActive").GetBoolean());
        Assert.True(body.GetProperty("isOrganizer").GetBoolean());
    }

    [Theory]
    [InlineData("student")]
    [InlineData("organizer")]
    public async Task Management_NonStaffWrites_Return403BeforeStorage(string role)
    {
        var repository = new ManagementRepository();
        using var host = Host(repository);
        using var client = Client(host, role);
        using var assign = await client.PostAsJsonAsync($"/clubs/{Guid.NewGuid()}/organizers", new { organizerId = Guid.NewGuid() });
        using var status = await client.PatchAsJsonAsync($"/clubs/{Guid.NewGuid()}/status", new { isActive = false });
        Assert.Equal(HttpStatusCode.Forbidden, assign.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, status.StatusCode);
        Assert.Equal(0, repository.Calls);
    }

    [Fact]
    public async Task Management_NoToken_AllOperationsReturn401()
    {
        using var host = Host(new ManagementRepository());
        using var client = host.CreateClient();
        using var assign = await client.PostAsJsonAsync($"/clubs/{Guid.NewGuid()}/organizers", new { organizerId = Guid.NewGuid() });
        using var status = await client.PatchAsJsonAsync($"/clubs/{Guid.NewGuid()}/status", new { isActive = true });
        using var eligibility = await client.GetAsync($"/clubs/{Guid.NewGuid()}/organizers/{Guid.NewGuid()}/eligibility");
        Assert.Equal(HttpStatusCode.Unauthorized, assign.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, status.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, eligibility.StatusCode);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Management_InvalidClubId_Returns400BeforeStorage(string id)
    {
        var repository = new ManagementRepository();
        using var host = Host(repository);
        using var client = Client(host, "staff");
        using var assign = await client.PostAsJsonAsync($"/clubs/{id}/organizers", new { organizerId = Guid.NewGuid() });
        using var status = await client.PatchAsJsonAsync($"/clubs/{id}/status", new { isActive = true });
        using var eligibility = await client.GetAsync($"/clubs/{id}/organizers/{Guid.NewGuid()}/eligibility");
        await Error(assign, HttpStatusCode.BadRequest, "invalid_club_id");
        await Error(status, HttpStatusCode.BadRequest, "invalid_club_id");
        await Error(eligibility, HttpStatusCode.BadRequest, "invalid_club_id");
        Assert.Equal(0, repository.Calls);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Assign_InvalidOrganizerId_Returns400BeforeStorage(string? organizerId)
    {
        var repository = new ManagementRepository();
        using var host = Host(repository);
        using var client = Client(host, "staff");
        using var response = await client.PostAsJsonAsync($"/clubs/{Guid.NewGuid()}/organizers", new { organizerId });
        await Error(response, HttpStatusCode.BadRequest, "invalid_organizer_id");
        Assert.Equal(0, repository.Calls);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Eligibility_InvalidOrganizerId_Returns400BeforeStorage(string organizerId)
    {
        var repository = new ManagementRepository();
        using var host = Host(repository);
        using var client = Client(host, "student");
        using var response = await client.GetAsync($"/clubs/{Guid.NewGuid()}/organizers/{organizerId}/eligibility");
        await Error(response, HttpStatusCode.BadRequest, "invalid_organizer_id");
        Assert.Equal(0, repository.Calls);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"isActive\":null}")]
    public async Task Status_MissingBoolean_Returns400BeforeStorage(string json)
    {
        var repository = new ManagementRepository();
        using var host = Host(repository);
        using var client = Client(host, "staff");
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        using var response = await client.PatchAsync($"/clubs/{Guid.NewGuid()}/status", content);
        await Error(response, HttpStatusCode.BadRequest, "invalid_club_status");
        Assert.Equal(0, repository.Calls);
    }

    [Fact]
    public async Task Management_UnknownClub_Returns404()
    {
        using var host = Host(new ManagementRepository());
        using var client = Client(host, "staff");
        var id = Guid.NewGuid();
        using var assign = await client.PostAsJsonAsync($"/clubs/{id}/organizers", new { organizerId = Guid.NewGuid() });
        using var status = await client.PatchAsJsonAsync($"/clubs/{id}/status", new { isActive = true });
        using var eligibility = await client.GetAsync($"/clubs/{id}/organizers/{Guid.NewGuid()}/eligibility");
        await Error(assign, HttpStatusCode.NotFound, "club_not_found");
        await Error(status, HttpStatusCode.NotFound, "club_not_found");
        await Error(eligibility, HttpStatusCode.NotFound, "club_not_found");
    }

    [Fact]
    public async Task Eligibility_UnassignedOrganizer_ReturnsFalseWithout404()
    {
        var repository = new ManagementRepository();
        var club = repository.Seed();
        using var host = Host(repository);
        using var client = Client(host, "student");
        using var response = await client.GetAsync($"/clubs/{club.Id}/organizers/{Guid.NewGuid()}/eligibility");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await Json(response);
        Assert.True(body.GetProperty("isActive").GetBoolean());
        Assert.False(body.GetProperty("isOrganizer").GetBoolean());
    }

    [Fact]
    public async Task Assign_ConcurrentDuplicates_OnlyOneSucceeds()
    {
        var repository = new ManagementRepository();
        var club = repository.Seed();
        using var host = Host(repository);
        using var client = Client(host, "staff");
        var organizerId = Guid.NewGuid();
        var responses = await Task.WhenAll(Enumerable.Range(0, 16).Select(_ =>
            client.PostAsJsonAsync($"/clubs/{club.Id}/organizers", new { organizerId })));
        try
        {
            Assert.Single(responses, item => item.StatusCode == HttpStatusCode.OK);
            Assert.Equal(15, responses.Count(item => item.StatusCode == HttpStatusCode.Conflict));
            foreach (var duplicate in responses.Where(item => item.StatusCode == HttpStatusCode.Conflict))
                await Error(duplicate, HttpStatusCode.Conflict, "duplicate_organizer");
        }
        finally { foreach (var response in responses) response.Dispose(); }
    }

    [Fact]
    public async Task Management_StorageUnavailable_ReturnsSafe503ForEveryOperation()
    {
        using var host = Host(new ManagementRepository { Failure = new ClubStorageUnavailableException("secret diagnostics") });
        using var client = Client(host, "staff");
        var id = Guid.NewGuid();
        using var assign = await client.PostAsJsonAsync($"/clubs/{id}/organizers", new { organizerId = Guid.NewGuid() });
        using var status = await client.PatchAsJsonAsync($"/clubs/{id}/status", new { isActive = false });
        using var eligibility = await client.GetAsync($"/clubs/{id}/organizers/{Guid.NewGuid()}/eligibility");
        foreach (var response in new[] { assign, status, eligibility })
        {
            await Error(response, HttpStatusCode.ServiceUnavailable, "storage_unavailable");
            Assert.DoesNotContain("secret diagnostics", await response.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task Management_InvalidInputWithMissingDatabase_ValidatesBeforeResolution()
    {
        using var client = Client(factory, "staff");
        using var assign = await client.PostAsJsonAsync($"/clubs/{Guid.NewGuid()}/organizers", new { organizerId = "invalid" });
        using var status = await client.PatchAsJsonAsync($"/clubs/{Guid.NewGuid()}/status", new { });
        using var eligibility = await client.GetAsync($"/clubs/{Guid.NewGuid()}/organizers/invalid/eligibility");
        await Error(assign, HttpStatusCode.BadRequest, "invalid_organizer_id");
        await Error(status, HttpStatusCode.BadRequest, "invalid_club_status");
        await Error(eligibility, HttpStatusCode.BadRequest, "invalid_organizer_id");
    }

    [Fact]
    public async Task Management_UnrelatedDefect_IsNotMaskedAs503()
    {
        using var host = Host(new ManagementRepository { Failure = new InvalidOperationException("test defect") });
        using var client = Client(host, "staff");
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.PostAsJsonAsync(
            $"/clubs/{Guid.NewGuid()}/organizers", new { organizerId = Guid.NewGuid() }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.PatchAsJsonAsync(
            $"/clubs/{Guid.NewGuid()}/status", new { isActive = false }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.GetAsync(
            $"/clubs/{Guid.NewGuid()}/organizers/{Guid.NewGuid()}/eligibility"));
    }

    [Fact]
    public async Task Management_CancelledRequests_PropagateBeforeResolvingStorage()
    {
        var resolved = false;
        var service = new ClubService(() =>
        {
            resolved = true;
            return new ManagementRepository();
        });
        using var source = new CancellationTokenSource();
        source.Cancel();
        var clubId = Guid.NewGuid().ToString();
        var organizerId = Guid.NewGuid().ToString();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.AssignOrganizerAsync(clubId, organizerId, source.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.SetStatusAsync(clubId, false, source.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetEligibilityAsync(clubId, organizerId, source.Token));
        Assert.False(resolved);
    }

    private WebApplicationFactory<Clubs.Api.Program> Host(IClubRepository repository) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IClubRepository>();
            services.AddSingleton(repository);
        }));

    private HttpClient Client(WebApplicationFactory<Clubs.Api.Program> host, string role)
    {
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", factory.Tokens.Create(role: role));
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
    }

    private static async Task Error(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        var body = await Json(response);
        Assert.Equal((int)status, body.GetProperty("status").GetInt32());
        Assert.Equal(code, body.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("title").GetString()));
        Assert.Equal(3, body.EnumerateObject().Count());
    }

    private sealed class ManagementRepository : IClubRepository
    {
        private readonly object gate = new();
        private readonly Dictionary<Guid, Club> clubs = new();
        private readonly HashSet<(Guid Club, Guid Organizer)> organizers = new();
        private int calls;
        public int Calls => calls;
        public Exception? Failure { get; init; }
        public Club Seed()
        {
            var club = new Club(Guid.NewGuid(), "Chess");
            clubs.Add(club.Id, club);
            return club;
        }
        private void Check(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            Interlocked.Increment(ref calls);
            if (Failure is not null) throw Failure;
        }
        public Task<Club?> GetAsync(Guid id, CancellationToken ct)
        {
            Check(ct);
            lock (gate) return Task.FromResult(clubs.GetValueOrDefault(id));
        }
        public Task<bool> TryAddAsync(Club club, CancellationToken ct)
        {
            Check(ct);
            lock (gate)
            {
                if (clubs.Values.Any(item => item.NormalizedName == club.NormalizedName)) return Task.FromResult(false);
                clubs.Add(club.Id, club);
                return Task.FromResult(true);
            }
        }
        public Task<OrganizerWriteResult> TryAddOrganizerAsync(ClubOrganizer assignment, CancellationToken ct)
        {
            Check(ct);
            lock (gate) return Task.FromResult(!clubs.ContainsKey(assignment.ClubId) ? OrganizerWriteResult.ClubNotFound :
                organizers.Add((assignment.ClubId, assignment.OrganizerId)) ? OrganizerWriteResult.Added : OrganizerWriteResult.Duplicate);
        }
        public Task<Club?> SetActiveAsync(Guid clubId, bool isActive, CancellationToken ct)
        {
            Check(ct);
            lock (gate)
            {
                var club = clubs.GetValueOrDefault(clubId);
                club?.SetActive(isActive);
                return Task.FromResult(club);
            }
        }
        public Task<ClubEligibility?> GetEligibilityAsync(Guid clubId, Guid organizerId, CancellationToken ct)
        {
            Check(ct);
            lock (gate)
            {
                var club = clubs.GetValueOrDefault(clubId);
                return Task.FromResult(club is null ? null : new ClubEligibility(clubId, organizerId,
                    club.IsActive, organizers.Contains((clubId, organizerId))));
            }
        }
    }
}
