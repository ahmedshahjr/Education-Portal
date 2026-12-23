using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class AssignmentSubmissionFileConfiguration : IEntityTypeConfiguration<AssignmentSubmissionFile>
{
    public void Configure(EntityTypeBuilder<AssignmentSubmissionFile> builder)
    {
        builder.Property(f => f.FileName).HasMaxLength(HomeworkFileRules.FileNameMaxLength);
        builder.Property(f => f.ContentType).HasMaxLength(100);
        builder.Property(f => f.Sha256).HasMaxLength(64);
        builder.HasOne<AssignmentSubmission>().WithMany().HasForeignKey(f => f.SubmissionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(f => f.CampusId).OnDelete(DeleteBehavior.Restrict);

        // A submission has up to HomeworkFileRules.MaxFiles files; the limit is checked when a file is added.
        builder.HasIndex(f => new { f.SchoolId, f.SubmissionId });
    }
}
