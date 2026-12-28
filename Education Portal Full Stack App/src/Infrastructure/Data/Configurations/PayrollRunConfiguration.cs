using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class PayrollRunConfiguration : IEntityTypeConfiguration<PayrollRun>
{
    public void Configure(EntityTypeBuilder<PayrollRun> builder)
    {
        // Row version from PostgreSQL (xmin): two racing disbursements cannot both save (double-disbursement guard).
        builder.Property<uint>("xmin")
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();
        builder.HasOne<School>().WithMany().HasForeignKey(r => r.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(r => r.CampusId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(r => r.PreparedBy).HasMaxLength(PayrollRun.PreparedByMaxLength).IsRequired();
        builder.Property(r => r.ApprovedBy).HasMaxLength(PayrollRun.PreparedByMaxLength);
        builder.Property(r => r.DisbursedBy).HasMaxLength(PayrollRun.PreparedByMaxLength);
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
        builder.Ignore(r => r.IsLocked);

        // One payroll run per campus and billing month, enforced by the database too (EDP-59).
        builder.HasIndex(r => new { r.CampusId, r.BillingMonth }).IsUnique();
        builder.HasIndex(r => new { r.SchoolId, r.Status });
    }
}

public class PayrollPostingConfiguration : IEntityTypeConfiguration<PayrollPosting>
{
    public void Configure(EntityTypeBuilder<PayrollPosting> builder)
    {
        builder.ToTable("PayrollPostings");
        builder.HasOne<School>().WithMany().HasForeignKey(p => p.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(p => p.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Run).WithMany().HasForeignKey(p => p.PayrollRunId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.JournalEntry).WithMany().HasForeignKey(p => p.JournalEntryId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(p => p.Gross).HasPrecision(18, 4);
        builder.Property(p => p.Deductions).HasPrecision(18, 4);
        builder.Property(p => p.StatutoryDeductions).HasPrecision(18, 4);
        builder.Property(p => p.Net).HasPrecision(18, 4);
        builder.Property(p => p.LastError).HasMaxLength(PayrollPosting.ErrorMaxLength);

        // One ledger entry per approved run, so a retry or a second job run never posts a run twice.
        builder.HasIndex(p => p.PayrollRunId).IsUnique();
        builder.HasIndex(p => new { p.SchoolId, p.Status });
    }
}
