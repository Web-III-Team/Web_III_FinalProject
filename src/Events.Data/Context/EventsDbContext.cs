using Microsoft.EntityFrameworkCore;
using Events.Domain.Entities;

namespace Events.Data.Context;

/// <summary>Owns the Event Planning persistence model in the events schema.</summary>
public sealed class EventsDbContext : DbContext
{
    /// <summary>Creates a context using the owning API's configured provider.</summary>
    public EventsDbContext(DbContextOptions<EventsDbContext> options) : base(options)
    {
    }

    /// <summary>Events owned solely by the Event Planning service.</summary>
    public DbSet<PlannedEvent> Events => Set<PlannedEvent>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("events");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EventsDbContext).Assembly);
    }
}
