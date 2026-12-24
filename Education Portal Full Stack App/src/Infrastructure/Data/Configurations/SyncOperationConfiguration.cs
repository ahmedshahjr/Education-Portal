using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class SyncOperationConfiguration : IEntityTypeConfiguration<SyncOperation>
{
    public void Configure(EntityTypeBuilder<SyncOperation> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(o => o.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(o => o.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FeeInvoice>().WithMany().HasForeignKey(o => o.FeeInvoiceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FeeReceipt>().WithMany().HasForeignKey(o => o.FeeReceiptId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DualPaymentConflict>().WithMany().HasForeignKey(o => o.DualPaymentConflictId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(o => o.RejectionCode).HasMaxLength(SyncOperation.RejectionCodeMaxLength);
        builder.Property(o => o.PayloadHash).HasMaxLength(SyncOperation.PayloadHashLength);

        // The idempotency key of the sync: a client operation is applied once per school and campus.
        builder.HasIndex(o => new { o.SchoolId, o.CampusId, o.ClientOperationId }).IsUnique();
        builder.HasIndex(o => new { o.SchoolId, o.BatchId });
    }
}
