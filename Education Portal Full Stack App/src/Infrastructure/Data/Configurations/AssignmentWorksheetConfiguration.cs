using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class AssignmentWorksheetConfiguration : IEntityTypeConfiguration<AssignmentWorksheet>
{
    public void Configure(EntityTypeBuilder<AssignmentWorksheet> builder)
    {
        builder.Property(w => w.FileName).HasMaxLength(HomeworkFileRules.FileNameMaxLength);
        builder.Property(w => w.ContentType).HasMaxLength(100);
        builder.Property(w => w.Sha256).HasMaxLength(64);
        builder.HasOne<Assignment>().WithMany().HasForeignKey(w => w.AssignmentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(w => w.CampusId).OnDelete(DeleteBehavior.Restrict);

        // A homework has up to HomeworkFileRules.MaxFiles worksheets; the limit is checked when one is added.
        builder.HasIndex(w => new { w.SchoolId, w.AssignmentId });
    }
}
