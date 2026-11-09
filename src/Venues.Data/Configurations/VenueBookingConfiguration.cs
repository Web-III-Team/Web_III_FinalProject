using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Venues.Domain.Entities;
using Venues.Domain.Enums;

namespace Venues.Data.Configurations;

public sealed class VenueBookingConfiguration : IEntityTypeConfiguration<VenueBooking>
{
    public void Configure(EntityTypeBuilder<VenueBooking> builder)
    {
        builder.ToTable("venue_bookings", "venues");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.Id).HasColumnName("id").IsRequired();
        builder.Property(b => b.RoomId).HasColumnName("room_id").IsRequired();
        builder.Property(b => b.EventId).HasColumnName("event_id").IsRequired();
        builder.Property(b => b.StartsAt).HasColumnName("starts_at").IsRequired();
        builder.Property(b => b.EndsAt).HasColumnName("ends_at").IsRequired();
        builder.Property(b => b.ExpectedAttendees).HasColumnName("expected_attendees").IsRequired();
        builder.Property(b => b.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .IsRequired();
        builder.Property(b => b.CreatedAt).HasColumnName("created_at").IsRequired();

        // Index to speed up overlap queries filtered to Active bookings
        builder.HasIndex(b => new { b.RoomId, b.Status });
    }
}
