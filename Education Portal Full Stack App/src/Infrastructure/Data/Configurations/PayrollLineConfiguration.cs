using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class PayrollLineConfiguration : IEntityTypeConfiguration<PayrollLine>
{
    public void Configure(EntityTypeBuilder<PayrollLine> builder)
    {
        builder.ToTable("PayrollLines");
        builder.HasOne<School>().WithMany().HasForeignKey(l => l.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(l => l.UserDetailsId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(l => l.Basic).HasPrecision(18, 4).IsRequired();
        builder.Property(l => l.Allowances).HasPrecision(18, 4).IsRequired();
        builder.Property(l => l.UnpaidLeave).HasPrecision(18, 4).IsRequired();
        builder.Property(l => l.LoanDeductions).HasPrecision(18, 4).IsRequired();
        builder.Property(l => l.StatutoryDeductions).HasPrecision(18, 4).IsRequired();
        builder.Property(l => l.NetPay).HasPrecision(18, 4).IsRequired();

        builder.ToTable(t => t.HasCheckConstraint("CK_PayrollLines_NetNotNegative", "\"NetPay\" >= 0"));

        builder.HasIndex(l => new { l.PayrollRunId, l.UserDetailsId }).IsUnique();
    }
}
