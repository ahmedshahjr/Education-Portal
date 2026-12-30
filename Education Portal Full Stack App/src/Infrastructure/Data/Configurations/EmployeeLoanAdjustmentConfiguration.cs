using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class EmployeeLoanAdjustmentConfiguration : IEntityTypeConfiguration<EmployeeLoanAdjustment>
{
    public void Configure(EntityTypeBuilder<EmployeeLoanAdjustment> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(a => a.SchoolId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(a => a.Amount).HasPrecision(18, 4).IsRequired();
        builder.Property(a => a.Note).HasMaxLength(EmployeeLoanAdjustment.NoteMaxLength).IsRequired();

        builder.ToTable(t => t.HasCheckConstraint("CK_EmployeeLoanAdjustments_AmountPositive", "\"Amount\" > 0"));

        // One settlement per loan, even when two arrive at once.
        builder.HasIndex(a => a.LoanId).IsUnique();
    }
}
