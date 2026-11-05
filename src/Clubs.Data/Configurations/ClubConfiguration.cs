using Clubs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clubs.Data.Configurations;

/// <summary>Maps clubs and their atomic canonical-name uniqueness constraint.</summary>
public sealed class ClubConfiguration : IEntityTypeConfiguration<Club>
{
    /// <summary>Name used to distinguish name conflicts from unrelated database failures.</summary>
    public const string NormalizedNameIndex = "ux_club_normalized_name";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Club> builder)
    {
        builder.ToTable("club", "clubs", table =>
        {
            table.HasCheckConstraint("ck_club_id_nonzero", "id <> '00000000-0000-0000-0000-000000000000'::uuid");
            table.HasCheckConstraint("ck_club_name_nonblank", "length(btrim(name)) > 0");
            table.HasCheckConstraint("ck_club_normalized_name_nonblank", "length(btrim(normalized_name)) > 0");
        });
        builder.HasKey(club => club.Id).HasName("pk_club");
        builder.Property(club => club.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(club => club.Name).HasColumnName("name")
            .HasMaxLength(Club.MaxNameLength).IsRequired();
        builder.Property(club => club.NormalizedName).HasColumnName("normalized_name")
            .HasMaxLength(Club.MaxNormalizedNameLength).UseCollation("C").IsRequired();
        builder.Property(club => club.IsActive).HasColumnName("is_active").IsRequired();
        builder.HasIndex(club => club.NormalizedName).IsUnique().HasDatabaseName(NormalizedNameIndex);
    }
}
