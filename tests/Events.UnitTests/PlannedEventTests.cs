using Events.Domain.Entities;
using Events.Domain.Exceptions;

namespace Events.UnitTests;

public sealed class PlannedEventTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 12, 0, 0, TimeSpan.FromHours(-5));
    private static PlannedEvent New() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), " Workshop ", " Details ", Start, Start.AddHours(1));

    [Fact]
    public void Constructor_ValidInput_StartsTrimmedUtcDraft()
    {
        var item = New();
        Assert.Equal("Workshop", item.Title);
        Assert.Equal("Details", item.Description);
        Assert.Equal(EventStatus.Draft, item.Status);
        Assert.Equal(1, item.Version);
        Assert.Equal(TimeSpan.Zero, item.StartsAt.Offset);
        Assert.Equal(Start.UtcDateTime, item.StartsAt.UtcDateTime);
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public void Constructor_EmptyReference_RejectsInput(int which)
    {
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        ids[which] = Guid.Empty;
        Assert.Throws<EventDomainException>(() => new PlannedEvent(ids[0], ids[1], ids[2], "Title", null, Start, Start.AddHours(1)));
    }

    [Theory]
    [InlineData(null)] [InlineData("")] [InlineData("  ")] [InlineData("bad\0title")] [InlineData("bad\ntitle")]
    public void Constructor_InvalidTitle_RejectsInput(string? title) =>
        Assert.Throws<EventDomainException>(() => new PlannedEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), title, null, Start, Start.AddHours(1)));

    [Fact]
    public void Constructor_UnpairedSurrogate_RejectsInvalidUtf16AtRuntime()
    {
        var title = "broken" + (char)0xD800;
        Assert.Throws<EventDomainException>(() => new PlannedEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), title, null, Start, Start.AddHours(1)));
    }

    [Fact]
    public void Constructor_TextBoundaries_AcceptsLimitRejectsExcess()
    {
        var id = Guid.NewGuid(); var club = Guid.NewGuid(); var actor = Guid.NewGuid();
        var item = new PlannedEvent(id, club, actor, new string('a', 200), new string('b', 2000), Start, Start.AddHours(1));
        Assert.Equal(200, item.Title.Length);
        Assert.Throws<EventDomainException>(() => new PlannedEvent(id, club, actor, new string('a', 201), null, Start, Start.AddHours(1)));
        Assert.Throws<EventDomainException>(() => new PlannedEvent(id, club, actor, "Title", new string('b', 2001), Start, Start.AddHours(1)));
    }

    [Fact]
    public void Constructor_Description_AllowsMultilineButRejectsInvalidText()
    {
        var item = New();
        item.EditDraft("Title", "first\nsecond", Start, Start.AddHours(1));
        Assert.Equal("first\nsecond", item.Description);
        Assert.Throws<EventDomainException>(() => item.EditDraft("Title", "bad\0description", Start, Start.AddHours(1)));
        Assert.Throws<EventDomainException>(() => item.EditDraft("Title", "bad\ud800", Start, Start.AddHours(1)));
        item.EditDraft("Title", " \t ", Start, Start.AddHours(1));
        Assert.Null(item.Description);
    }

    [Fact]
    public void Constructor_TimePrecision_RejectsCollapsedRange()
    {
        var start = Start.AddTicks(3);
        Assert.Throws<EventDomainException>(() => new PlannedEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Title", null, start, start.AddTicks(1)));
        var item = new PlannedEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Title", null, start, start.AddTicks(20));
        Assert.Equal(0, item.StartsAt.Ticks % 10);
        Assert.Equal(0, item.EndsAt.Ticks % 10);
    }

    [Theory]
    [InlineData(0)] [InlineData(-1)]
    public void Constructor_NonpositiveRange_RejectsInput(int minutes) =>
        Assert.Throws<EventDomainException>(() => new PlannedEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Title", null, Start, Start.AddMinutes(minutes)));

    [Fact]
    public void Edit_ValidDraft_IncrementsRevisionAndPreservesOwnership()
    {
        var item = New(); var owner = item.OrganizerId; var club = item.ClubId; var id = item.Id;
        item.EditDraft("New title", null, Start.AddDays(1), Start.AddDays(1).AddHours(2));
        Assert.Equal(2, item.Version);
        Assert.Equal("New title", item.Title);
        Assert.Equal((id, club, owner), (item.Id, item.ClubId, item.OrganizerId));
    }

    [Fact]
    public void Edit_InvalidInput_DoesNotPartiallyChangeAggregate()
    {
        var item = New();
        Assert.Throws<EventDomainException>(() => item.EditDraft("New", "Other", Start, Start.AddMinutes(-1)));
        Assert.Equal("Workshop", item.Title); Assert.Equal("Details", item.Description); Assert.Equal(1, item.Version);
    }

    [Fact]
    public void Edit_PublishedEvent_RejectsMutation()
    {
        var item = New(); item.Publish();
        Assert.Throws<EventDomainException>(() => item.EditDraft("New", null, Start, Start.AddHours(1)));
        Assert.Equal(EventStatus.Published, item.Status); Assert.Equal(2, item.Version);
        Assert.Throws<EventDomainException>(() => item.Publish());
    }
}
