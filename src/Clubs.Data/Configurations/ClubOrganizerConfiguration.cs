using Clubs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clubs.Data.Configurations;

/// <summary>Maps organizer membership with only a service-local club foreign key.</summary>
public sealed class ClubOrganizerConfiguration : IEntityTypeConfiguration<ClubOrganizer>
{
    /// <summary>The composite uniqueness constraint used for duplicate assignment detection.</summary>
    public const string PrimaryKey = "pk_club_organizer";
    /// <summary>The local foreign key used for missing-club detection.</summary>
    public const string ClubForeignKey = "fk_club_organizer_club";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ClubOrganizer> builder)
    {
        builder.ToTable("organizer", "clubs", table =>
            table.HasCheckConstraint("ck_club_organizer_id_nonzero",
                "organizer_id <> '00000000-0000-0000-0000-000000000000'::uuid"));
        builder.HasKey(assignment => new { assignment.ClubId, assignment.OrganizerId }).HasName(PrimaryKey);
        builder.Property(assignment => assignment.ClubId).HasColumnName("club_id").ValueGeneratedNever();
        builder.Property(assignment => assignment.OrganizerId).HasColumnName("organizer_id").ValueGeneratedNever();
        builder.HasOne<Club>().WithMany().HasForeignKey(assignment => assignment.ClubId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName(ClubForeignKey);
    }
}
