using Events.Data.Context;
using Events.Data.Repositories;
using Events.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Events.IntegrationTests;

[CollectionDefinition("Events PostgreSQL", DisableParallelization = true)]
public sealed class EventsPostgresCollection;
public sealed class EventsPostgresFactAttribute : FactAttribute
{
    public EventsPostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("EVENTS_TEST_CONNECTION")))
            Skip = "Isolated EVENTS_TEST_CONNECTION is not configured; use events_test or events_test_* database.";
    }
}

[Collection("Events PostgreSQL")]
[Trait("Category", "PostgreSQL")]
public sealed class PostgresEventRepositoryTests
{
    [EventsPostgresFact]
    public async Task Migrations_ReapplyAndFreshContext_ReloadsUtcDraft()
    {
        await using var database = await TestDatabase.CreateAsync(); var item = database.NewEvent();
        await using(var context = database.Context()) { await context.Database.MigrateAsync(); await new EfEventRepository(context).AddAsync(item, CancellationToken.None); }
        await using var reloaded = database.Context();
        var result = await new EfEventRepository(reloaded).GetAsync(item.Id, CancellationToken.None);
        Assert.NotNull(result); Assert.Equal(item.Title, result.Title); Assert.Equal(item.OrganizerId, result.OrganizerId);
        Assert.Equal(item.StartsAt, result.StartsAt); Assert.Equal(TimeSpan.Zero, result.StartsAt.Offset);
        Assert.Equal(EventStatus.Draft, result.Status); Assert.Equal(1, result.Version); Assert.Empty(reloaded.ChangeTracker.Entries());
    }

    [EventsPostgresFact]
    public async Task DraftUpdate_ConcurrentExpectedVersion_OnlyOneWriteSucceeds()
    {
        await using var database = await TestDatabase.CreateAsync(); var item = database.NewEvent();
        await using(var context = database.Context()) await new EfEventRepository(context).AddAsync(item, CancellationToken.None);
        var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(async i =>
        {
            await using var context = database.Context(); var repository = new EfEventRepository(context);
            var snapshot = new PlannedEvent(item.Id, item.ClubId, item.OrganizerId, item.Title, item.Description, item.StartsAt, item.EndsAt);
            snapshot.EditDraft($"Edit {i}", null, item.StartsAt, item.EndsAt);
            return await repository.TryUpdateDraftAsync(snapshot, 1, CancellationToken.None);
        }));
        Assert.Equal(1, results.Count(x => x));
        await using var verification = database.Context(); var saved = await new EfEventRepository(verification).GetAsync(item.Id, CancellationToken.None);
        Assert.NotNull(saved); Assert.Equal(2, saved.Version); Assert.StartsWith("Edit ", saved.Title);
    }

    [EventsPostgresFact]
    public async Task DraftUpdate_WrongOwnerOrPublishedState_DoesNotOverwrite()
    {
        await using var database = await TestDatabase.CreateAsync(); var item = database.NewEvent(); item.Publish();
        await using(var context = database.Context()) await new EfEventRepository(context).AddAsync(item, CancellationToken.None);
        var draft = new PlannedEvent(item.Id, item.ClubId, item.OrganizerId, "Attempt", null, item.StartsAt, item.EndsAt);
        draft.EditDraft("Rejected", null, item.StartsAt, item.EndsAt);
        draft.EditDraft("Still rejected", null, item.StartsAt, item.EndsAt);
        // Expected revision matches the stored publication revision: only the state guard denies this.
        await using(var context = database.Context()) Assert.False(await new EfEventRepository(context).TryUpdateDraftAsync(draft, 2, CancellationToken.None));
        var ownedDraft = database.NewEvent();
        await using(var context = database.Context()) await new EfEventRepository(context).AddAsync(ownedDraft,CancellationToken.None);
        var forged = new PlannedEvent(ownedDraft.Id,ownedDraft.ClubId,Guid.NewGuid(),"Forged",null,ownedDraft.StartsAt,ownedDraft.EndsAt);
        forged.EditDraft("Rejected owner",null,ownedDraft.StartsAt,ownedDraft.EndsAt);
        await using(var context = database.Context()) Assert.False(await new EfEventRepository(context).TryUpdateDraftAsync(forged,1,CancellationToken.None));
        await using var verification = database.Context(); var saved = await new EfEventRepository(verification).GetAsync(item.Id, CancellationToken.None);
        Assert.NotNull(saved); Assert.Equal(EventStatus.Published, saved.Status); Assert.Equal(item.Title, saved.Title);
    }

    [EventsPostgresFact]
    public async Task Lifecycle_PublicationAndCancellationRace_OnlyOneTransitionWins()
    {
        await using var database=await TestDatabase.CreateAsync();var item=database.NewEvent();
        await using(var context=database.Context())await new EfEventRepository(context).AddAsync(item,CancellationToken.None);
        var published=new PlannedEvent(item.Id,item.ClubId,item.OrganizerId,"Do not overwrite content",null,item.StartsAt,item.EndsAt);published.Publish();
        var cancelled=new PlannedEvent(item.Id,item.ClubId,item.OrganizerId,"Also not content",null,item.StartsAt,item.EndsAt);cancelled.Cancel();
        var outcomes=await Task.WhenAll(new[]{published,cancelled}.Select(async target=>
        {await using var context=database.Context();return await new EfEventRepository(context).TryTransitionAsync(target,EventStatus.Draft,1,CancellationToken.None);}));
        Assert.Equal(1,outcomes.Count(result=>result));
        await using var verify=database.Context();var saved=await new EfEventRepository(verify).GetAsync(item.Id,CancellationToken.None);
        Assert.NotNull(saved);Assert.Equal(2,saved.Version);Assert.Equal(item.Title,saved.Title);Assert.Equal(item.Description,saved.Description);
        Assert.True(saved.Status is EventStatus.Published or EventStatus.Cancelled);
    }

    [EventsPostgresFact]
    public async Task Lifecycle_EditAndPublishRace_OnlyOneWriteWins()
    {
        await using var database=await TestDatabase.CreateAsync();var item=database.NewEvent();
        await using(var context=database.Context())await new EfEventRepository(context).AddAsync(item,CancellationToken.None);
        var edit=new PlannedEvent(item.Id,item.ClubId,item.OrganizerId,item.Title,null,item.StartsAt,item.EndsAt);edit.EditDraft("Race edit",null,item.StartsAt,item.EndsAt);
        var publish=new PlannedEvent(item.Id,item.ClubId,item.OrganizerId,item.Title,null,item.StartsAt,item.EndsAt);publish.Publish();
        async Task<bool> SaveEdit(){await using var context=database.Context();return await new EfEventRepository(context).TryUpdateDraftAsync(edit,1,CancellationToken.None);}
        async Task<bool> SavePublish(){await using var context=database.Context();return await new EfEventRepository(context).TryTransitionAsync(publish,EventStatus.Draft,1,CancellationToken.None);}
        var outcomes=await Task.WhenAll(SaveEdit(),SavePublish());Assert.Equal(1,outcomes.Count(result=>result));
        await using var verify=database.Context();var saved=await new EfEventRepository(verify).GetAsync(item.Id,CancellationToken.None);Assert.NotNull(saved);Assert.Equal(2,saved.Version);
        Assert.Equal(outcomes[0]?EventStatus.Draft:EventStatus.Published,saved.Status);Assert.Equal(outcomes[0]?"Race edit":item.Title,saved.Title);
    }

    [EventsPostgresFact]
    public async Task Lifecycle_GuardsRejectWrongOwnerAndStaleState_ValidCancellationPersists()
    {
        await using var database=await TestDatabase.CreateAsync();var item=database.NewEvent();item.Publish();
        await using(var context=database.Context())await new EfEventRepository(context).AddAsync(item,CancellationToken.None);
        var forged=new PlannedEvent(item.Id,item.ClubId,Guid.NewGuid(),item.Title,null,item.StartsAt,item.EndsAt);forged.EditDraft(item.Title,null,item.StartsAt,item.EndsAt);forged.Cancel();
        await using(var context=database.Context())Assert.False(await new EfEventRepository(context).TryTransitionAsync(forged,EventStatus.Published,2,CancellationToken.None));
        item.Cancel();
        await using(var context=database.Context())Assert.False(await new EfEventRepository(context).TryTransitionAsync(item,EventStatus.Draft,2,CancellationToken.None));
        await using(var context=database.Context())Assert.True(await new EfEventRepository(context).TryTransitionAsync(item,EventStatus.Published,2,CancellationToken.None));
        await using var verify=database.Context();var saved=await new EfEventRepository(verify).GetAsync(item.Id,CancellationToken.None);Assert.NotNull(saved);Assert.Equal(EventStatus.Cancelled,saved.Status);Assert.Equal(3,saved.Version);
    }

    private sealed class TestDatabase(string connection) : IAsyncDisposable
    {
        private readonly List<Guid> ids = new();
        public PlannedEvent NewEvent()
        {
            var id = Guid.NewGuid(); ids.Add(id);
            return new(id, Guid.NewGuid(), Guid.NewGuid(), $"Event {id:N}", null,
                new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 1, 13, 0, 0, TimeSpan.Zero));
        }
        public EventsDbContext Context() => new(new DbContextOptionsBuilder<EventsDbContext>().UseNpgsql(connection, options => options.MigrationsHistoryTable("__EFMigrationsHistory", "events")).Options);
        public static async Task<TestDatabase> CreateAsync()
        {
            var connection = Environment.GetEnvironmentVariable("EVENTS_TEST_CONNECTION")!;
            var settings = new NpgsqlConnectionStringBuilder(connection); var name = settings.Database;
            if(name is null || !(name == "events_test" || name.StartsWith("events_test_",StringComparison.Ordinal))) throw new InvalidOperationException("Tests require isolated events_test or events_test_* database.");
            await using(var verified = new NpgsqlConnection(connection)) { await verified.OpenAsync(); await using var command = new NpgsqlCommand("SELECT current_database()",verified); Assert.Equal(name,(string?)await command.ExecuteScalarAsync()); }
            var database = new TestDatabase(connection); await using var context = database.Context(); await context.Database.MigrateAsync(); return database;
        }
        public async ValueTask DisposeAsync()
        {
            if(ids.Count == 0) return;
            await using var context = Context(); await context.Events.Where(item => ids.Contains(item.Id)).ExecuteDeleteAsync();
        }
    }
}
