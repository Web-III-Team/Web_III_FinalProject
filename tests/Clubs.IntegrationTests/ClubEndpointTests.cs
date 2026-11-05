using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Clubs.Api.Application;
using Clubs.Data.Repositories;
using Clubs.Domain.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clubs.IntegrationTests;

public sealed class ClubEndpointTests(SecurityFactory factory) : IClassFixture<SecurityFactory>
{
    [Fact]
    public async Task CreateAndGet_StaffCreates_ReadRolesSeePersistedContract()
    {
        using var host = Host(new TestClubRepository());
        using var staff = Client(host, "staff");
        using var created = await staff.PostAsJsonAsync("/clubs", new { name = "  Chess Club  " });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var saved = await Json(created);
        var id = saved.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal("Chess Club", saved.GetProperty("name").GetString());
        Assert.True(saved.GetProperty("isActive").GetBoolean());
        Assert.Equal(3, saved.EnumerateObject().Count());
        Assert.Equal($"/clubs/{id}", created.Headers.Location?.OriginalString);
        foreach (var role in new[] { "student", "organizer", "staff" })
        {
            using var reader = Client(host, role);
            using var response = await reader.GetAsync(created.Headers.Location);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(saved.ToString(), (await Json(response)).ToString());
        }
    }

    [Theory]
    [InlineData("student")]
    [InlineData("organizer")]
    public async Task Create_NonStaff_Returns403WithoutRepositoryWrite(string role)
    {
        var repository = new TestClubRepository();
        using var host = Host(repository);
        using var client = Client(host, role);
        using var response = await client.PostAsJsonAsync("/clubs", new { name = "Chess" });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, repository.WriteCount);
    }

    [Fact]
    public async Task Clubs_NoToken_RejectsCreateAndRead()
    {
        using var host = Host(new TestClubRepository());
        using var client = host.CreateClient();
        using var create = await client.PostAsJsonAsync("/clubs", new { name = "Chess" });
        using var read = await client.GetAsync($"/clubs/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, create.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, read.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t")]
    [InlineData("Chess\0Club")]
    [InlineData("Chess\nClub")]
    public async Task Create_InvalidName_Returns400WithoutRepositoryWrite(string? name)
    {
        var repository = new TestClubRepository();
        using var host = Host(repository);
        using var client = Client(host, "staff");
        using var response = await client.PostAsJsonAsync("/clubs", new { name });
        await AssertError(response, HttpStatusCode.BadRequest, "invalid_club_name");
        Assert.Equal(0, repository.WriteCount);
    }

    [Fact]
    public async Task Create_NameTooLong_Returns400()
    {
        using var host = Host(new TestClubRepository());
        using var client = Client(host, "staff");
        using var response = await client.PostAsJsonAsync("/clubs", new { name = new string('x', 101) });
        await AssertError(response, HttpStatusCode.BadRequest, "invalid_club_name");
    }

    [Theory]
    [InlineData("not-a-uuid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Get_InvalidId_Returns400(string id)
    {
        using var host = Host(new TestClubRepository());
        using var client = Client(host, "student");
        using var response = await client.GetAsync($"/clubs/{id}");
        await AssertError(response, HttpStatusCode.BadRequest, "invalid_club_id");
    }

    [Fact]
    public async Task Get_UnknownId_Returns404()
    {
        using var host = Host(new TestClubRepository());
        using var client = Client(host, "student");
        using var response = await client.GetAsync($"/clubs/{Guid.NewGuid()}");
        await AssertError(response, HttpStatusCode.NotFound, "club_not_found");
    }

    [Fact]
    public async Task Create_ConcurrentCanonicalDuplicates_OnlyOneSucceeds()
    {
        var repository = new TestClubRepository();
        using var host = Host(repository);
        using var client = Client(host, "staff");
        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(i =>
            client.PostAsJsonAsync("/clubs", new { name = i % 2 == 0 ? "Chess" : " ｃｈｅｓｓ " })));
        try
        {
            Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
            Assert.Equal(19, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
            foreach (var response in responses.Where(response => response.StatusCode == HttpStatusCode.Conflict))
                await AssertError(response, HttpStatusCode.Conflict, "duplicate_club_name");
            Assert.Equal(1, repository.WriteCount);
        }
        finally { foreach (var response in responses) response.Dispose(); }
    }

    [Fact]
    public async Task StorageUnavailable_CreateAndRead_ReturnSafe503()
    {
        using var host = Host(new TestClubRepository { Failure = new ClubStorageUnavailableException("private diagnostic") });
        using var client = Client(host, "staff");
        using var create = await client.PostAsJsonAsync("/clubs", new { name = "Chess" });
        using var read = await client.GetAsync($"/clubs/{Guid.NewGuid()}");
        await AssertError(create, HttpStatusCode.ServiceUnavailable, "storage_unavailable");
        await AssertError(read, HttpStatusCode.ServiceUnavailable, "storage_unavailable");
        Assert.DoesNotContain("private diagnostic", await create.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Create_InvalidNameWithMissingDatabase_ValidatesBeforeResolvingStorage()
    {
        using var client = Client(factory, "staff");
        using var response = await client.PostAsJsonAsync("/clubs", new { name = " " });
        await AssertError(response, HttpStatusCode.BadRequest, "invalid_club_name");
    }

    [Fact]
    public async Task Create_MissingDatabase_Returns503()
    {
        using var client = Client(factory, "staff");
        using var response = await client.PostAsJsonAsync("/clubs", new { name = "Chess" });
        await AssertError(response, HttpStatusCode.ServiceUnavailable, "storage_unavailable");
    }

    [Theory]
    [InlineData("Disable")]
    [InlineData("Require")]
    [InlineData("VerifyCA")]
    public async Task Create_ProductionWithoutVerifyFull_RejectsBeforeDatabaseAccess(string sslMode)
    {
        using var production = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:ClubsDb"] = $"Host=localhost;Port=1;Database=unused;Username=unused;SSL Mode={sslMode}"
                }));
        });
        using var client = Client(production, "staff");
        using var response = await client.PostAsJsonAsync("/clubs", new { name = "Chess" });
        await AssertError(response, HttpStatusCode.ServiceUnavailable, "storage_unavailable");
        // Repository resolution verifies this is configuration denial, not a network failure.
        using var scope = production.Services.CreateScope();
        var failure = Assert.Throws<ClubStorageUnavailableException>(() =>
            scope.ServiceProvider.GetRequiredService<IClubRepository>());
        Assert.Contains("validated TLS", failure.Message);
    }

    [Fact]
    public async Task Create_UnrelatedRepositoryDefect_IsNotReportedAsOutage()
    {
        using var host = Host(new TestClubRepository { Failure = new InvalidOperationException("test defect") });
        using var client = Client(host, "staff");
        // TestServer propagates unhandled application exceptions in the Testing environment.
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            client.PostAsJsonAsync("/clubs", new { name = "Chess" }));
        Assert.Equal("test defect", exception.Message);
    }

    [Fact]
    public async Task ClubService_CancelledRequest_PropagatesCancellationBeforeStorage()
    {
        var repositoryResolved = false;
        var service = new ClubService(() =>
        {
            repositoryResolved = true;
            return new TestClubRepository();
        });
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.CreateAsync("Chess", cancelled.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetAsync(Guid.NewGuid().ToString(), cancelled.Token));
        Assert.False(repositoryResolved);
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

    private static async Task AssertError(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        var error = await Json(response);
        Assert.Equal((int)status, error.GetProperty("status").GetInt32());
        Assert.Equal(code, error.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("title").GetString()));
        Assert.Equal(3, error.EnumerateObject().Count());
    }

    private sealed class TestClubRepository : IClubRepository
    {
        private readonly object gate = new();
        private readonly Dictionary<Guid, Club> clubs = new();
        public Exception? Failure { get; init; }
        public int WriteCount { get; private set; }

        public Task<Club?> GetAsync(Guid id, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (Failure is not null) throw Failure;
            lock (gate) return Task.FromResult(clubs.GetValueOrDefault(id));
        }

        public Task<bool> TryAddAsync(Club club, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (Failure is not null) throw Failure;
            lock (gate)
            {
                if (clubs.Values.Any(item => item.NormalizedName == club.NormalizedName)) return Task.FromResult(false);
                clubs.Add(club.Id, club);
                WriteCount++;
                return Task.FromResult(true);
            }
        }

        public Task<OrganizerWriteResult> TryAddOrganizerAsync(ClubOrganizer assignment, CancellationToken ct) =>
            throw new NotSupportedException("This create/read fixture does not exercise management operations.");

        public Task<Club?> SetActiveAsync(Guid clubId, bool isActive, CancellationToken ct) =>
            throw new NotSupportedException("This create/read fixture does not exercise management operations.");

        public Task<ClubEligibility?> GetEligibilityAsync(Guid clubId, Guid organizerId, CancellationToken ct) =>
            throw new NotSupportedException("This create/read fixture does not exercise management operations.");
    }
}
