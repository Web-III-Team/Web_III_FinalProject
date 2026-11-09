using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Attendance.Data.Configurations;

public sealed class CheckInSessionConfiguration : IEntityTypeConfiguration<CheckInSession>
{
    public void Configure(EntityTypeBuilder<CheckInSession> builder)
    {
        builder.ToTable("check_in_sessions");
        builder.HasKey(x => x.EventId);
        builder.Property(x => x.OpenedAt).IsRequired();
        builder.Property(x => x.ClosedAt);
        builder.Ignore(x => x.Status);
    }
}
