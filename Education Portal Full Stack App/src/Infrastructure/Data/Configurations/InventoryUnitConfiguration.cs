using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class InventoryUnitConfiguration : IEntityTypeConfiguration<InventoryUnit>
{
    public void Configure(EntityTypeBuilder<InventoryUnit> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(u => u.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(u => u.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(u => u.CurrentHolderUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(u => u.SerialNumber).IsRequired().HasMaxLength(InventoryUnit.SerialNumberMaxLength);
        builder.Property(u => u.Name).IsRequired().HasMaxLength(InventoryUnit.NameMaxLength);
        builder.Property(u => u.Category).IsRequired().HasMaxLength(InventoryUnit.CategoryMaxLength);
        builder.Property(u => u.RetirementReason).HasMaxLength(InventoryUnit.RetirementReasonMaxLength);
        builder.Property(u => u.PurchaseCost).HasPrecision(18, 2);

        // The serial number (asset tag) is unique per campus (EDP-68).
        builder.HasIndex(u => new { u.CampusId, u.SerialNumber }).IsUnique();
    }
}
