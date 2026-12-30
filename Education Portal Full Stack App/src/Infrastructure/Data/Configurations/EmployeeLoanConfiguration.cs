using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class EmployeeLoanConfiguration : IEntityTypeConfiguration<EmployeeLoan>
{
    public void Configure(EntityTypeBuilder<EmployeeLoan> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(l => l.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(l => l.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(l => l.UserDetailsId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(l => l.Principal).HasPrecision(18, 4).IsRequired();
        builder.Property(l => l.Reason).HasMaxLength(EmployeeLoan.ReasonMaxLength).IsRequired();
        builder.Property(l => l.DecidedBy).HasMaxLength(450);
        builder.Property(l => l.LoanNumber).HasMaxLength(EmployeeLoan.LoanNumberMaxLength).IsRequired();

        builder.Ignore(l => l.OutstandingBalance);
        builder.Ignore(l => l.Installments);
        builder.HasOne(l => l.Adjustment).WithOne().HasForeignKey<EmployeeLoanAdjustment>(a => a.LoanId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany<EmployeeLoanInstallment>("_installments").WithOne().HasForeignKey(i => i.LoanId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation("_installments").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_EmployeeLoans_PrincipalPositive", "\"Principal\" > 0");
            t.HasCheckConstraint("CK_EmployeeLoans_InstallmentCount", "\"InstallmentCount\" BETWEEN 1 AND 120");
        });

        // One open loan (pending or active) per staff member, enforced by the database too (EDP-58).
        builder.HasIndex(l => l.UserDetailsId).IsUnique().HasFilter("\"Status\" IN (1, 2)").HasDatabaseName("IX_EmployeeLoans_OneOpenPerStaff");
        builder.HasIndex(l => new { l.CampusId, l.Status });
        builder.HasIndex(l => new { l.SchoolId, l.UserDetailsId, l.Status });
        builder.HasIndex(l => new { l.SchoolId, l.LoanNumber }).IsUnique();
    }
}
