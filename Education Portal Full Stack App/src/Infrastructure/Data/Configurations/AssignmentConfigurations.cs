using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.Property(a => a.Title).HasMaxLength(Assignment.TitleMaxLength);
        builder.Property(a => a.Instructions).HasMaxLength(Assignment.InstructionsMaxLength);
        builder.HasOne<Course>().WithMany().HasForeignKey(a => a.CourseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Campus>().WithMany().HasForeignKey(a => a.CampusId).OnDelete(DeleteBehavior.Restrict);

        // A course's assignments, newest first (EDP-61).
        builder.HasIndex(a => new { a.SchoolId, a.CourseId, a.PublishedAt });
    }
}

public class AssignmentSubmissionConfiguration : IEntityTypeConfiguration<AssignmentSubmission>
{
    public void Configure(EntityTypeBuilder<AssignmentSubmission> builder)
    {
        builder.Property(s => s.Feedback).HasMaxLength(Assignment.FeedbackMaxLength);
        builder.HasOne<Campus>().WithMany().HasForeignKey(s => s.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Assignment>().WithMany().HasForeignKey(s => s.AssignmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(s => s.StudentUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        // One submission per student and assignment, so a regrade updates the row (EDP-61).
        builder.HasIndex(s => new { s.SchoolId, s.AssignmentId, s.StudentUserDetailsId }).IsUnique();
    }
}
