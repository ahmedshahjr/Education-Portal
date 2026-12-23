using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class FeeHeadConfiguration : IEntityTypeConfiguration<FeeHead>
{
    public void Configure(EntityTypeBuilder<FeeHead> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(f => f.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(f => f.LedgerAccount).WithMany().HasForeignKey(f => f.LedgerAccountId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(f => f.Code).IsRequired().HasMaxLength(FeeHead.CodeMaxLength);
        builder.Property(f => f.Name).IsRequired().HasMaxLength(FeeHead.NameMaxLength);

        // A fee head code is unique within its school (another school may use the same code).
        builder.HasIndex(f => new { f.SchoolId, f.Code }).IsUnique();
    }
}

public class FeeScheduleConfiguration : IEntityTypeConfiguration<FeeSchedule>
{
    public void Configure(EntityTypeBuilder<FeeSchedule> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(s => s.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(s => s.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FeeHead>().WithMany().HasForeignKey(s => s.FeeHeadId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(s => s.AcademicYear).IsRequired().HasMaxLength(FeeSchedule.AcademicYearMaxLength);
        builder.Property(s => s.Amount).HasPrecision(18, 4);
        builder.Property(s => s.LateFeePerDay).HasPrecision(18, 4);
        builder.Property(s => s.LateFeeCap).HasPrecision(18, 4);
        builder.Property(s => s.SiblingDiscountPercent).HasPrecision(5, 2);

        // One schedule per campus, year, grade and fee head.
        builder.HasIndex(s => new { s.SchoolId, s.CampusId, s.AcademicYear, s.Level, s.FeeHeadId }).IsUnique();
    }
}
