using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class EmployeeLoanInstallmentConfiguration : IEntityTypeConfiguration<EmployeeLoanInstallment>
{
    public void Configure(EntityTypeBuilder<EmployeeLoanInstallment> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(i => i.SchoolId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(i => i.Amount).HasPrecision(18, 4).IsRequired();

        builder.ToTable(t => t.HasCheckConstraint("CK_EmployeeLoanInstallments_AmountPositive", "\"Amount\" > 0"));

        builder.HasIndex(i => new { i.LoanId, i.Number }).IsUnique();
        builder.HasIndex(i => new { i.SchoolId, i.DueMonth, i.IsRecovered });
    }
}
