using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class FeeReceiptConfiguration : IEntityTypeConfiguration<FeeReceipt>
{
    public void Configure(EntityTypeBuilder<FeeReceipt> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(r => r.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(r => r.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FeeInvoice>().WithMany().HasForeignKey(r => r.FeeInvoiceId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(r => r.Number).IsRequired().HasMaxLength(FeeReceipt.NumberMaxLength);
        builder.Property(r => r.Amount).HasPrecision(18, 2);
        builder.Property(r => r.Reference).HasMaxLength(FeeReceipt.ReferenceMaxLength);
        builder.Property(r => r.CollectedBy).IsRequired().HasMaxLength(FeeReceipt.UserIdMaxLength);

        builder.HasIndex(r => new { r.SchoolId, r.Number }).IsUnique();
        builder.HasIndex(r => new { r.SchoolId, r.IdempotencyKey }).IsUnique();
        builder.HasIndex(r => new { r.SchoolId, r.FeeInvoiceId });
    }
}
