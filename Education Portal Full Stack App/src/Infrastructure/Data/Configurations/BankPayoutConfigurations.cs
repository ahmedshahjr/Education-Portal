using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class BankPayoutConfiguration : IEntityTypeConfiguration<BankPayout>
{
    public void Configure(EntityTypeBuilder<BankPayout> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(p => p.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(p => p.CampusId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(p => p.Reference).HasMaxLength(BankPayout.ReferenceMaxLength);
        builder.Property(p => p.Amount).HasPrecision(18, 2);

        // A statement reference is recorded once per school, so a payout cannot be counted twice.
        builder.HasIndex(p => new { p.SchoolId, p.Reference }).IsUnique();
        builder.HasIndex(p => new { p.SchoolId, p.CampusId, p.PaidOn });
    }
}
