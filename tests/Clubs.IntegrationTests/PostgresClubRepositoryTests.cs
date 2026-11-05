using Clubs.Data.Context;
using Clubs.Data.Repositories;
using Clubs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Clubs.IntegrationTests;

[CollectionDefinition("Clubs PostgreSQL", DisableParallelization = true)]
public sealed class ClubsPostgresCollection;

public sealed class ClubsPostgresFactAttribute : FactAttribute
{
    public ClubsPostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CLUBS_TEST_CONNECTION")))
            Skip = "Isolated CLUBS_TEST_CONNECTION is not configured; use clubs_test or clubs_test_* database.";
    }
}

[Collection("Clubs PostgreSQL")]
[Trait("Category", "PostgreSQL")]
public sealed class PostgresClubRepositoryTests
{
    [ClubsPostgresFact]
    public async Task Migration_ReapplyAndFreshContext_ReloadsPersistedClub()
    {
        await using var database = await TestDatabase.CreateAsync();
        var id = database.NextId();
        var name = $"Chess {Guid.NewGuid():N}";
        await using (var context = database.Context())
        {
            await context.Database.MigrateAsync();
            Assert.True(await new EfClubRepository(context).TryAddAsync(new Club(id, $" {name} "), CancellationToken.None));
        }
        await using (var reloaded = database.Context())
        {
            var saved = await new EfClubRepository(reloaded).GetAsync(id, CancellationToken.None);
            Assert.NotNull(saved);
            Assert.Equal(id, saved.Id);
            Assert.Equal(name, saved.Name);
            Assert.True(saved.IsActive);
            Assert.Equal(name.ToUpperInvariant(), saved.NormalizedName);
            Assert.Empty(reloaded.ChangeTracker.Entries());
        }
    }

    [ClubsPostgresFact]
    public async Task Repository_ConcurrentCanonicalDuplicates_OnlyOneInsertSucceeds()
    {
        await using var database = await TestDatabase.CreateAsync();
        var token = Guid.NewGuid().ToString("N");
        var candidates = Enumerable.Range(0, 12).Select(i =>
            new Club(database.NextId(), i % 2 == 0 ? $"Chess {token}" : $" chess {token} ")).ToArray();
        var results = await Task.WhenAll(candidates.Select(async candidate =>
        {
            await using var context = database.Context();
            return await new EfClubRepository(context).TryAddAsync(candidate, CancellationToken.None);
        }));
        Assert.Equal(1, results.Count(result => result));
        await using var verification = database.Context();
        Assert.Equal(1, await verification.Clubs.CountAsync(club => club.NormalizedName == candidates[0].NormalizedName));
    }

    [ClubsPostgresFact]
    public async Task Repository_DuplicatePrimaryKey_IsNotMisreportedAsDuplicateName()
    {
        await using var database = await TestDatabase.CreateAsync();
        var id = database.NextId();
        await using (var context = database.Context())
        {
            Assert.True(await new EfClubRepository(context).TryAddAsync(
                new Club(id, $"First {Guid.NewGuid():N}"), CancellationToken.None));
        }
        await using var duplicateContext = database.Context();
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() =>
            new EfClubRepository(duplicateContext).TryAddAsync(
                new Club(id, $"Different {Guid.NewGuid():N}"), CancellationToken.None));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, ((PostgresException)exception.InnerException!).SqlState);
        Assert.Equal("pk_club", ((PostgresException)exception.InnerException!).ConstraintName);
    }

    [ClubsPostgresFact]
    public async Task Organizer_ConcurrentAssignments_OnlyOneSucceeds()
    {
        await using var database = await TestDatabase.CreateAsync();
        var clubId = database.NextId();
        var organizerId = Guid.NewGuid();
        await using (var context = database.Context())
            Assert.True(await new EfClubRepository(context).TryAddAsync(
                new Club(clubId, $"Organizers {Guid.NewGuid():N}"), CancellationToken.None));
        var results = await Task.WhenAll(Enumerable.Range(0, 12).Select(async _ =>
        {
            await using var context = database.Context();
            return await new EfClubRepository(context).TryAddOrganizerAsync(
                new ClubOrganizer(clubId, organizerId), CancellationToken.None);
        }));
        Assert.Equal(1, results.Count(result => result == OrganizerWriteResult.Added));
        Assert.Equal(11, results.Count(result => result == OrganizerWriteResult.Duplicate));
        await using var verification = database.Context();
        Assert.Equal(1, await verification.ClubOrganizers.CountAsync(item => item.ClubId == clubId));
    }

    [ClubsPostgresFact]
    public async Task Organizer_MissingLocalClub_ReturnsClubNotFound()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var context = database.Context();
        var clubId = database.NextId();
        var result = await new EfClubRepository(context).TryAddOrganizerAsync(
            new ClubOrganizer(clubId, Guid.NewGuid()), CancellationToken.None);
        Assert.Equal(OrganizerWriteResult.ClubNotFound, result);
        Assert.Empty(context.ChangeTracker.Entries<ClubOrganizer>());
        Assert.False(await context.ClubOrganizers.AnyAsync(item => item.ClubId == clubId));
    }

    [ClubsPostgresFact]
    public async Task StatusAndEligibility_FreshContext_PreserveInactiveMembershipAndIdempotence()
    {
        await using var database = await TestDatabase.CreateAsync();
        var clubId = database.NextId();
        var organizerId = Guid.NewGuid();
        await using (var context = database.Context())
        {
            var repository = new EfClubRepository(context);
            Assert.True(await repository.TryAddAsync(new Club(clubId, $"Lifecycle {Guid.NewGuid():N}"), CancellationToken.None));
            Assert.Equal(OrganizerWriteResult.Added, await repository.TryAddOrganizerAsync(
                new ClubOrganizer(clubId, organizerId), CancellationToken.None));
            Assert.False((await repository.SetActiveAsync(clubId, false, CancellationToken.None))!.IsActive);
            Assert.False((await repository.SetActiveAsync(clubId, false, CancellationToken.None))!.IsActive);
        }
        await using (var reloaded = database.Context())
        {
            var repository = new EfClubRepository(reloaded);
            var eligibility = await repository.GetEligibilityAsync(clubId, organizerId, CancellationToken.None);
            Assert.NotNull(eligibility);
            Assert.False(eligibility.IsActive);
            Assert.True(eligibility.IsOrganizer);
            var nonMember = await repository.GetEligibilityAsync(clubId, Guid.NewGuid(), CancellationToken.None);
            Assert.NotNull(nonMember);
            Assert.False(nonMember.IsActive);
            Assert.False(nonMember.IsOrganizer);
            Assert.Empty(reloaded.ChangeTracker.Entries());
            Assert.Null(await repository.GetEligibilityAsync(Guid.NewGuid(), organizerId, CancellationToken.None));
            Assert.Null(await repository.SetActiveAsync(Guid.NewGuid(), true, CancellationToken.None));
            Assert.True((await repository.SetActiveAsync(clubId, true, CancellationToken.None))!.IsActive);
        }
        await using var verification = database.Context();
        var final = await new EfClubRepository(verification).GetEligibilityAsync(clubId, organizerId, CancellationToken.None);
        Assert.NotNull(final);
        Assert.True(final.IsActive);
        Assert.True(final.IsOrganizer);
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly string connection;
        private readonly List<Guid> ids = new();
        private TestDatabase(string connection) => this.connection = connection;

        public Guid NextId()
        {
            var id = Guid.NewGuid();
            ids.Add(id);
            return id;
        }

        public ClubsDbContext Context() => new(new DbContextOptionsBuilder<ClubsDbContext>()
            .UseNpgsql(connection, options => options.MigrationsHistoryTable("__EFMigrationsHistory", "clubs"))
            .Options);

        public static async Task<TestDatabase> CreateAsync()
        {
            var connection = Environment.GetEnvironmentVariable("CLUBS_TEST_CONNECTION")!;
            var settings = new NpgsqlConnectionStringBuilder(connection);
            var name = settings.Database;
            if (name is null || !(name == "clubs_test" || name.StartsWith("clubs_test_", StringComparison.Ordinal)))
                throw new InvalidOperationException("Clubs integration tests require a dedicated clubs_test or clubs_test_* database.");
            // Confirm the actual destination before any migration, write or cleanup.
            await using (var verified = new NpgsqlConnection(connection))
            {
                await verified.OpenAsync();
                await using var command = new NpgsqlCommand("SELECT current_database()", verified);
                Assert.Equal(name, (string?)await command.ExecuteScalarAsync());
            }
            var database = new TestDatabase(connection);
            await using var context = database.Context();
            await context.Database.MigrateAsync();
            return database;
        }

        public async ValueTask DisposeAsync()
        {
            if (ids.Count == 0) return;
            await using var context = Context();
            // Delete only the random IDs owned by this test; never drop/truncate the schema.
            await context.Clubs.Where(club => ids.Contains(club.Id)).ExecuteDeleteAsync();
        }
    }
}
