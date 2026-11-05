using Microsoft.EntityFrameworkCore;

namespace Events.Data.Context;

/// <summary>Owns the Event Planning persistence model in the events schema.</summary>
public sealed class EventsDbContext : DbContext
{
    /// <summary>Creates a context using the owning API's configured provider.</summary>
    public EventsDbContext(DbContextOptions<EventsDbContext> options) : base(options)
    {
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("events");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EventsDbContext).Assembly);
    }
}
