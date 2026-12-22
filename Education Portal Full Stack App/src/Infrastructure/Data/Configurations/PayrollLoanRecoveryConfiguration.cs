using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class PayrollLoanRecoveryConfiguration : IEntityTypeConfiguration<PayrollLoanRecovery>
{
    public void Configure(EntityTypeBuilder<PayrollLoanRecovery> builder)
    {
        builder.ToTable("PayrollLoanRecoveries");
        builder.HasOne<School>().WithMany().HasForeignKey(r => r.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(r => r.UserDetailsId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<EmployeeLoanInstallment>().WithMany().HasForeignKey(r => r.EmployeeLoanInstallmentId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(r => r.Amount).HasPrecision(18, 4).IsRequired();
        builder.ToTable(t => t.HasCheckConstraint("CK_PayrollLoanRecoveries_AmountPositive", "\"Amount\" > 0"));

        // An instalment is recovered by one run only.
        builder.HasIndex(r => r.EmployeeLoanInstallmentId).IsUnique();
    }
}
