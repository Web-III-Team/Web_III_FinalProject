using Events.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Events.Data.Configurations;

/// <summary>Maps events without creating foreign keys to other services.</summary>
public sealed class PlannedEventConfiguration : IEntityTypeConfiguration<PlannedEvent>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PlannedEvent> builder)
    {
        builder.ToTable("event", "events", table =>
        {
            table.HasCheckConstraint("ck_event_ids_nonzero", "id <> '00000000-0000-0000-0000-000000000000'::uuid AND club_id <> '00000000-0000-0000-0000-000000000000'::uuid AND organizer_id <> '00000000-0000-0000-0000-000000000000'::uuid");
            table.HasCheckConstraint("ck_event_title_nonblank", "length(btrim(title)) > 0");
            table.HasCheckConstraint("ck_event_time_range", "ends_at > starts_at");
            table.HasCheckConstraint("ck_event_status", "status IN ('Draft','Published','Cancelled')");
            table.HasCheckConstraint("ck_event_version_positive", "version > 0");
        });
        builder.HasKey(item => item.Id).HasName("pk_event");
        builder.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(item => item.ClubId).HasColumnName("club_id");
        builder.Property(item => item.OrganizerId).HasColumnName("organizer_id");
        builder.Property(item => item.Title).HasColumnName("title").HasMaxLength(PlannedEvent.MaxTitleLength).IsRequired();
        builder.Property(item => item.Description).HasColumnName("description").HasMaxLength(PlannedEvent.MaxDescriptionLength);
        builder.Property(item => item.StartsAt).HasColumnName("starts_at").HasColumnType("timestamp(6) with time zone").HasPrecision(6);
        builder.Property(item => item.EndsAt).HasColumnName("ends_at").HasColumnType("timestamp(6) with time zone").HasPrecision(6);
        builder.Property(item => item.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(item => item.Version).HasColumnName("version").IsConcurrencyToken();
    }
}
