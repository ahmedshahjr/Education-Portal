using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class FeeReceiptPostingConfiguration : IEntityTypeConfiguration<FeeReceiptPosting>
{
    public void Configure(EntityTypeBuilder<FeeReceiptPosting> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(p => p.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(p => p.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Receipt).WithMany().HasForeignKey(p => p.FeeReceiptId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.JournalEntry).WithMany().HasForeignKey(p => p.JournalEntryId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(p => p.Amount).HasPrecision(18, 2);
        builder.Property(p => p.LastError).HasMaxLength(FeeReceiptPosting.ErrorMaxLength);
        // Two runs posting the same row at once (the job and a retry by hand): the second save changes nothing and rolls back.
        builder.Property(p => p.Status).IsConcurrencyToken();

        // One posting per receipt: taking the payment or the ledger job running twice never posts a receipt twice.
        builder.HasIndex(p => new { p.SchoolId, p.FeeReceiptId }).IsUnique();
        builder.HasIndex(p => new { p.SchoolId, p.Status });
    }
}
