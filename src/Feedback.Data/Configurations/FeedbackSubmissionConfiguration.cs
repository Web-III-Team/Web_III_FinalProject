using Feedback.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Feedback.Data.Configurations;

public sealed class FeedbackSubmissionConfiguration : IEntityTypeConfiguration<FeedbackSubmission>
{
    public void Configure(EntityTypeBuilder<FeedbackSubmission> builder)
    {
        builder.ToTable("feedback_submissions", "feedback");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.Id).HasColumnName("id").IsRequired();
        builder.Property(f => f.EventId).HasColumnName("event_id").IsRequired();
        builder.Property(f => f.AttendanceId).HasColumnName("attendance_id").IsRequired();
        builder.Property(f => f.Rating).HasColumnName("rating").IsRequired();
        builder.Property(f => f.Comment).HasColumnName("comment").HasMaxLength(1000);
        builder.Property(f => f.SubmittedAt).HasColumnName("submitted_at").IsRequired();

        // One submission per attendance record
        builder.HasIndex(f => f.AttendanceId).IsUnique();
    }
}
