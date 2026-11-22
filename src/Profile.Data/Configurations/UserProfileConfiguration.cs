using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Profile.Domain.Entities;

namespace Profile.Data.Configurations;

/// <summary>Maps <see cref="UserProfile"/> to <c>profile.profiles</c> (see database/profile/schema.sql).</summary>
public sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.ToTable("profiles");
        builder.HasKey(p => p.UserId);
        builder.Property(p => p.UserId).HasColumnName("user_id").ValueGeneratedNever();
        builder.Property(p => p.PictureObjectKey).HasColumnName("picture_object_key").HasColumnType("text");
        builder.Property(p => p.PictureContentType).HasColumnName("content_type").HasMaxLength(32);
        builder.Property(p => p.PictureSizeBytes).HasColumnName("size_bytes");
        builder.Property(p => p.UpdatedAt).HasColumnName("updated_at").IsRequired();
        builder.Ignore(p => p.HasPicture);
    }
}
