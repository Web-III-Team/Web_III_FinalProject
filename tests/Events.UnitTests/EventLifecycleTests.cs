using Events.Domain.Entities;
using Events.Domain.Exceptions;

namespace Events.UnitTests;

public sealed class EventLifecycleTests
{
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void Cancel_DraftOrPublished_AdvancesOnceAndPreservesContent(bool published)
    {
        var start = new DateTimeOffset(2026,12,1,12,0,0,TimeSpan.Zero);
        var item = new PlannedEvent(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),"Title","Details",start,start.AddHours(1));
        if(published) item.Publish();
        var version = item.Version;
        item.Cancel(); item.Cancel();
        Assert.Equal(EventStatus.Cancelled,item.Status); Assert.Equal(version+1,item.Version);
        Assert.Equal("Title",item.Title); Assert.Equal("Details",item.Description); Assert.Equal(start,item.StartsAt);
        Assert.Throws<EventDomainException>(()=>item.Publish());
        Assert.Throws<EventDomainException>(()=>item.EditDraft("Rejected",null,start,start.AddHours(2)));
        Assert.Equal(version+1,item.Version); Assert.Equal("Title",item.Title);
    }
}
