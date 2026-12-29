using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class FeePostingConfiguration : IEntityTypeConfiguration<FeePosting>
{
    public void Configure(EntityTypeBuilder<FeePosting> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(p => p.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(p => p.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Invoice).WithMany().HasForeignKey(p => p.FeeInvoiceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.JournalEntry).WithMany().HasForeignKey(p => p.JournalEntryId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(p => p.Amount).HasPrecision(18, 4);
        builder.Property(p => p.TaxAmount).HasPrecision(18, 4);
        builder.Property(p => p.LastError).HasMaxLength(FeePosting.ErrorMaxLength);

        // One posting per invoice: billing or the ledger job running twice never posts a fee twice (EDP-46).
        builder.HasIndex(p => new { p.SchoolId, p.FeeInvoiceId }).IsUnique();
        builder.HasIndex(p => new { p.SchoolId, p.Status });
    }
}
