using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class DualPaymentConflictConfiguration : IEntityTypeConfiguration<DualPaymentConflict>
{
    public void Configure(EntityTypeBuilder<DualPaymentConflict> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(c => c.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(c => c.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FeeInvoice>().WithMany().HasForeignKey(c => c.FeeInvoiceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FeeReceipt>().WithMany().HasForeignKey(c => c.FeeReceiptId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<JournalEntry>().WithMany().HasForeignKey(c => c.JournalEntryId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(c => c.ExcessAmount).HasPrecision(18, 2);
        builder.Property(c => c.ResolutionReason).HasMaxLength(DualPaymentConflict.ResolutionReasonMaxLength);

        builder.HasIndex(c => new { c.SchoolId, c.FeeReceiptId }).IsUnique();
        builder.HasIndex(c => new { c.SchoolId, c.FeeInvoiceId });
    }
}
