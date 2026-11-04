using Microsoft.EntityFrameworkCore;
using Venues.Domain.Entities;
using Venues.Domain.Enums;

namespace Venues.Data.Context;

public sealed class VenuesDbContext : DbContext
{
    public VenuesDbContext(DbContextOptions<VenuesDbContext> options) : base(options) { }

    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<VenueBooking> VenueBookings => Set<VenueBooking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("venues");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(VenuesDbContext).Assembly);
    }
}
