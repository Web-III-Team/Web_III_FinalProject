using Events.Data.Repositories;
using Events.Domain.Entities;
using System.Reflection;

namespace Events.IntegrationTests;

internal sealed class LifecycleRepository : IEventRepository
{
    private readonly object gate = new();
    private readonly Dictionary<Guid,PlannedEvent> items = new();
    public int Writes { get; private set; }
    public Exception? Failure { get; set; }
    public PlannedEvent Seed(bool published=false)
    {
        var start=new DateTimeOffset(2026,12,1,12,0,0,TimeSpan.Zero);
        var item=new PlannedEvent(Guid.NewGuid(),Guid.NewGuid(),Guid.Parse(TestTokens.Subject),"Workshop","Details",start,start.AddHours(1));
        if(published)item.Publish(); lock(gate)items[item.Id]=Copy(item); return item;
    }
    public Task<PlannedEvent?> GetAsync(Guid id,CancellationToken ct)
    { ct.ThrowIfCancellationRequested(); if(Failure is not null)throw Failure; lock(gate)return Task.FromResult(items.TryGetValue(id,out var item)?Copy(item):null); }
    public Task AddAsync(PlannedEvent item,CancellationToken ct)
    { ct.ThrowIfCancellationRequested(); if(Failure is not null)throw Failure; lock(gate){items.Add(item.Id,Copy(item));Writes++;}return Task.CompletedTask; }
    public Task<bool> TryUpdateDraftAsync(PlannedEvent updated,long expectedVersion,CancellationToken ct) => Update(updated,EventStatus.Draft,expectedVersion,ct);
    public Task<bool> TryTransitionAsync(PlannedEvent updated,EventStatus expectedStatus,long expectedVersion,CancellationToken ct)=>Update(updated,expectedStatus,expectedVersion,ct);
    private Task<bool> Update(PlannedEvent updated,EventStatus expectedStatus,long expectedVersion,CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested(); if(Failure is not null)throw Failure;
        lock(gate)
        {
            if(!items.TryGetValue(updated.Id,out var item)||item.Version!=expectedVersion||item.Status!=expectedStatus||item.OrganizerId!=updated.OrganizerId)return Task.FromResult(false);
            items[updated.Id]=Copy(updated); Writes++; return Task.FromResult(true);
        }
    }
    // Snapshot copying is test-only: properties are immutable strings or value types.
    private static PlannedEvent Copy(PlannedEvent item)=>(PlannedEvent)typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(item,null)!;
}
