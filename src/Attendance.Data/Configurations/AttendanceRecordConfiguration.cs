using Attendance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Attendance.Data.Configurations;

public sealed class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("attendance_records");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EventId).IsRequired();
        builder.Property(x => x.RegistrationId).IsRequired();
        builder.Property(x => x.StudentId).IsRequired();
        builder.Property(x => x.CheckedInAt).IsRequired();
        builder.HasIndex(x => x.RegistrationId).IsUnique();
    }
}
