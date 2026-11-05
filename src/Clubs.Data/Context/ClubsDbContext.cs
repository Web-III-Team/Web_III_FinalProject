using Clubs.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Clubs.Data.Context;

/// <summary>Owns the Club Registry persistence model in the clubs schema.</summary>
public sealed class ClubsDbContext : DbContext
{
    /// <summary>Creates a context using the owning API's configured provider.</summary>
    public ClubsDbContext(DbContextOptions<ClubsDbContext> options) : base(options)
    {
    }

    /// <summary>Clubs owned exclusively by Club Registry.</summary>
    public DbSet<Club> Clubs => Set<Club>();

    /// <summary>Organizer assignments owned by Club Registry.</summary>
    public DbSet<ClubOrganizer> ClubOrganizers => Set<ClubOrganizer>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("clubs");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClubsDbContext).Assembly);
    }
}
