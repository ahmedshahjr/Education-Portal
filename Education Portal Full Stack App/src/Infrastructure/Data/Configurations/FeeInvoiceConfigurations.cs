using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class FeeInvoiceConfiguration : IEntityTypeConfiguration<FeeInvoice>
{
    public void Configure(EntityTypeBuilder<FeeInvoice> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(i => i.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(i => i.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(i => i.StudentUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(i => i.Lines);
        builder.HasMany<FeeInvoiceLine>("_lines").WithOne().HasForeignKey(l => l.InvoiceId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(i => i.Number).IsRequired().HasMaxLength(FeeInvoice.NumberMaxLength);
        builder.Property(i => i.VoidReason).HasMaxLength(FeeInvoice.VoidReasonMaxLength);
        builder.Property(i => i.LateFineWaivedReason).HasMaxLength(FeeInvoice.VoidReasonMaxLength);
        builder.Property(i => i.AcademicYear).IsRequired().HasMaxLength(FeeInvoice.AcademicYearMaxLength);
        builder.Property(i => i.BillingPeriod).IsRequired().HasMaxLength(FeeInvoice.BillingPeriodLength).IsFixedLength();
        builder.Property(i => i.Gross).HasPrecision(18, 4);
        builder.Property(i => i.Discount).HasPrecision(18, 4);
        builder.Property(i => i.Net).HasPrecision(18, 4);
        builder.Property(i => i.LateFine).HasPrecision(18, 4);
        builder.Property(i => i.Paid).HasPrecision(18, 4);
        builder.Property(i => i.Balance).HasPrecision(18, 4);
        builder.Property(i => i.Tax).HasPrecision(18, 4);
        builder.Property(i => i.TaxRateSnapshot).HasPrecision(5, 2);
        builder.Property(i => i.CountryPackCode).HasMaxLength(CountryPack.CodeMaxLength);
        builder.Property(i => i.PreviousArrears).HasPrecision(18, 4);

        builder.HasIndex(i => new { i.SchoolId, i.Number }).IsUnique();

        // One invoice per student, year and billing period: bulk billing can run twice without billing twice (EDP-41).
        builder.HasIndex(i => new { i.SchoolId, i.StudentUserDetailsId, i.AcademicYear, i.BillingPeriod }).IsUnique();
        builder.HasIndex(i => new { i.SchoolId, i.CampusId, i.Status });
    }
}

public class FeeInvoiceLineConfiguration : IEntityTypeConfiguration<FeeInvoiceLine>
{
    public void Configure(EntityTypeBuilder<FeeInvoiceLine> builder)
    {
        // Singular, as the migration created it. A DbSet named FeeInvoiceLines would otherwise pick the plural name.
        builder.ToTable("FeeInvoiceLine");
        builder.HasOne<School>().WithMany().HasForeignKey(l => l.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<FeeHead>().WithMany().HasForeignKey(l => l.FeeHeadId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(l => l.Amount).HasPrecision(18, 4);
        builder.Property(l => l.Discount).HasPrecision(18, 4);
        builder.Property(l => l.Net).HasPrecision(18, 4);
        builder.Property(l => l.LateFeePerDay).HasPrecision(18, 4);
        builder.Property(l => l.LateFeeCap).HasPrecision(18, 4);
        builder.Property(l => l.LateFine).HasPrecision(18, 4);
        builder.Property(l => l.TaxRate).HasPrecision(5, 2);
        builder.Property(l => l.Tax).HasPrecision(18, 4);
    }
}

public class FeeInstallmentConfiguration : IEntityTypeConfiguration<FeeInstallment>
{
    public void Configure(EntityTypeBuilder<FeeInstallment> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(f => f.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<FeeInvoice>().WithMany().HasForeignKey(f => f.InvoiceId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(f => f.Amount).HasPrecision(18, 4);
        builder.HasIndex(f => new { f.InvoiceId, f.Sequence }).IsUnique();
    }
}
