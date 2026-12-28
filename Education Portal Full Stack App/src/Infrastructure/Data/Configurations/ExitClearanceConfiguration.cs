using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class ExitClearanceConfiguration : IEntityTypeConfiguration<ExitClearance>
{
    public void Configure(EntityTypeBuilder<ExitClearance> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(e => e.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(e => e.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(e => e.StaffUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(e => e.Reason).IsRequired().HasMaxLength(ExitClearance.ReasonMaxLength);
        builder.Property(e => e.LibraryRemarks).HasMaxLength(ExitClearance.RemarksMaxLength);
        builder.Property(e => e.InventoryRemarks).HasMaxLength(ExitClearance.RemarksMaxLength);
        builder.Property(e => e.LoansRemarks).HasMaxLength(ExitClearance.RemarksMaxLength);
        builder.Property(e => e.ExitDate).IsRequired();

        // The open-exit check of a person reads this index: one staff member has at most one open clearance.
        builder.HasIndex(e => new { e.SchoolId, e.StaffUserDetailsId });
    }
}
