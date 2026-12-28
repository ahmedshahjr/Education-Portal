using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class FeeReceiptReversalConfiguration : IEntityTypeConfiguration<FeeReceiptReversal>
{
    public void Configure(EntityTypeBuilder<FeeReceiptReversal> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(r => r.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(r => r.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FeeReceipt>().WithMany().HasForeignKey(r => r.FeeReceiptId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FeeInvoice>().WithMany().HasForeignKey(r => r.FeeInvoiceId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(r => r.Amount).HasPrecision(18, 2);
        builder.Property(r => r.Reason).IsRequired().HasMaxLength(FeeReceiptReversal.ReasonMaxLength);
        builder.Property(r => r.ApprovedBy).IsRequired().HasMaxLength(FeeReceiptReversal.UserIdMaxLength);

        // A receipt is reversed at most once.
        builder.HasIndex(r => new { r.SchoolId, r.FeeReceiptId }).IsUnique();
    }
}
