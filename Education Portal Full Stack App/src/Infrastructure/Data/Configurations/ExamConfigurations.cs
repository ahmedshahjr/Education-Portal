using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class ExamTermConfiguration : IEntityTypeConfiguration<ExamTerm>
{
    public void Configure(EntityTypeBuilder<ExamTerm> builder)
    {
        builder.Property(t => t.Name).HasMaxLength(ExamTerm.NameMaxLength);
        builder.Property(t => t.AcademicYear).HasMaxLength(ExamTerm.AcademicYearMaxLength);
        builder.Property(t => t.PublishedByAccountId).HasMaxLength(ExamTerm.AccountIdMaxLength);
        builder.HasOne<Campus>().WithMany().HasForeignKey(t => t.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<GradingScale>().WithMany().HasForeignKey(t => t.GradingScaleId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(t => new { t.SchoolId, t.CampusId, t.AcademicYear });
    }
}

public class ExamPaperConfiguration : IEntityTypeConfiguration<ExamPaper>
{
    public void Configure(EntityTypeBuilder<ExamPaper> builder)
    {
        builder.HasOne<ExamTerm>().WithMany().HasForeignKey(p => p.ExamTermId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Course>().WithMany().HasForeignKey(p => p.CourseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Assessment>().WithMany().HasForeignKey(p => p.AssessmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Campus>().WithMany().HasForeignKey(p => p.CampusId).OnDelete(DeleteBehavior.Restrict);

        // One paper per course per term, and one assessment holds the marks of at most one paper.
        builder.HasIndex(p => new { p.SchoolId, p.ExamTermId, p.CourseId }).IsUnique();
        builder.HasIndex(p => p.AssessmentId).IsUnique();
    }
}

public class MarkSheetConfiguration : IEntityTypeConfiguration<MarkSheet>
{
    public void Configure(EntityTypeBuilder<MarkSheet> builder)
    {
        builder.Property(s => s.SubmittedByAccountId).HasMaxLength(MarkSheet.AccountIdMaxLength);
        builder.Property(s => s.DecidedByAccountId).HasMaxLength(MarkSheet.AccountIdMaxLength);
        builder.Property(s => s.ReturnRemarks).HasMaxLength(MarkSheet.ReturnRemarksMaxLength);
        builder.HasOne<ExamPaper>().WithMany().HasForeignKey(s => s.ExamPaperId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Campus>().WithMany().HasForeignKey(s => s.CampusId).OnDelete(DeleteBehavior.Restrict);

        // One mark sheet per paper (EDP-36).
        builder.HasIndex(s => s.ExamPaperId).IsUnique();
    }
}

public class MarkSheetEventConfiguration : IEntityTypeConfiguration<MarkSheetEvent>
{
    public void Configure(EntityTypeBuilder<MarkSheetEvent> builder)
    {
        builder.Property(e => e.AccountId).HasMaxLength(MarkSheet.AccountIdMaxLength);
        builder.Property(e => e.Remarks).HasMaxLength(MarkSheet.ReturnRemarksMaxLength);
        builder.HasOne<MarkSheet>().WithMany(s => s.Events).HasForeignKey(e => e.MarkSheetId).OnDelete(DeleteBehavior.Restrict);
    }
}
