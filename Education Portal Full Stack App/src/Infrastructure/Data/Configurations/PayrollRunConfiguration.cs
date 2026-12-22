using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class PayrollRunConfiguration : IEntityTypeConfiguration<PayrollRun>
{
    public void Configure(EntityTypeBuilder<PayrollRun> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(r => r.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(r => r.CampusId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(r => r.PreparedBy).HasMaxLength(PayrollRun.PreparedByMaxLength).IsRequired();
        builder.Property(r => r.ApprovedBy).HasMaxLength(PayrollRun.PreparedByMaxLength);
        builder.Property(r => r.BillingMonth).IsRequired();

        builder.Ignore(r => r.Lines);
        builder.HasMany<PayrollLine>("_lines").WithOne().HasForeignKey(l => l.PayrollRunId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(r => r.LoanRecoveries);
        builder.HasMany<PayrollLoanRecovery>("_loanRecoveries").WithOne().HasForeignKey(l => l.PayrollRunId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation("_loanRecoveries").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(r => r.TotalBasic);
        builder.Ignore(r => r.TotalDeductions);
        builder.Ignore(r => r.TotalNet);

        // One payroll run per campus and billing month, enforced by the database too (EDP-59).
        builder.HasIndex(r => new { r.CampusId, r.BillingMonth }).IsUnique();
        builder.HasIndex(r => new { r.SchoolId, r.Status });
    }
}
