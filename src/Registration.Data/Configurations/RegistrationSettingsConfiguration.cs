using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Registration.Domain.Entities;

namespace Registration.Data.Configurations;

public sealed class RegistrationSettingsConfiguration : IEntityTypeConfiguration<RegistrationSettings>
{
    public void Configure(EntityTypeBuilder<RegistrationSettings> builder)
    {
        builder.ToTable("event_settings");
        builder.HasKey(x => x.EventId);
        builder.Property(x => x.Capacity).IsRequired();
        builder.Property(x => x.OpensAt).IsRequired();
        builder.Property(x => x.ClosesAt).IsRequired();
        builder.Property(x => x.ActiveCount).IsRequired();
        builder.Ignore(x => x.RemainingCapacity);
    }
}

