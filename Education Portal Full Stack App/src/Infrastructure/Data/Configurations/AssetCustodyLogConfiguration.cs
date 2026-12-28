using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class AssetCustodyLogConfiguration : IEntityTypeConfiguration<AssetCustodyLog>
{
    public void Configure(EntityTypeBuilder<AssetCustodyLog> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(l => l.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(l => l.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<InventoryUnit>().WithMany().HasForeignKey(l => l.InventoryUnitId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(l => l.UserDetailsId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(l => l.IssueCondition).IsRequired().HasMaxLength(AssetCustodyLog.ConditionMaxLength);
        builder.Property(l => l.ReturnCondition).HasMaxLength(AssetCustodyLog.ConditionMaxLength);

        // The exit gate reads the open periods of one person: index by holder and open return date.
        builder.HasIndex(l => new { l.SchoolId, l.UserDetailsId, l.ReturnedOn });
        builder.HasIndex(l => new { l.InventoryUnitId, l.ReturnedOn });

        // One custodian at a time, also when two requests issue the same asset at once (EDP-68).
        builder.HasIndex(l => l.InventoryUnitId).IsUnique().HasFilter("\"ReturnedOn\" IS NULL");
    }
}
