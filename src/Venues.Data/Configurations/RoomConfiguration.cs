using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Venues.Domain.Entities;

namespace Venues.Data.Configurations;

public sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("rooms", "venues");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id).HasColumnName("id").IsRequired();
        builder.Property(r => r.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
        builder.Property(r => r.Building).HasColumnName("building").HasMaxLength(200).IsRequired();
        builder.Property(r => r.Capacity).HasColumnName("capacity").IsRequired();

        builder.HasIndex(r => r.Name).IsUnique();
    }
}
