using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Clubs.Data.Context;

/// <summary>Creates the owning context for explicit EF migration tooling only.</summary>
public sealed class ClubsDbContextFactory : IDesignTimeDbContextFactory<ClubsDbContext>
{
    /// <inheritdoc />
    public ClubsDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__ClubsDb");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Set ConnectionStrings__ClubsDb before running Club Registry migration tooling.");
        var options = new DbContextOptionsBuilder<ClubsDbContext>();
        options.UseNpgsql(connectionString,
            postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", "clubs"));
        return new ClubsDbContext(options.Options);
    }
}
