using Microsoft.EntityFrameworkCore;
using Profile.Domain.Entities;

namespace Profile.Data.Context;

/// <summary>EF Core context for the isolated <c>profile</c> schema.</summary>
public sealed class ProfileDbContext(DbContextOptions<ProfileDbContext> options) : DbContext(options)
{
    /// <summary>User profiles keyed by identity-provider user ID.</summary>
    public DbSet<UserProfile> Profiles => Set<UserProfile>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("profile");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProfileDbContext).Assembly);
    }
}
