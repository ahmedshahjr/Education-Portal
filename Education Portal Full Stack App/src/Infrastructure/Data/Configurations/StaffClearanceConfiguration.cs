using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class StaffClearanceConfiguration : IEntityTypeConfiguration<StaffClearance>
{
    public void Configure(EntityTypeBuilder<StaffClearance> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(c => c.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(c => c.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(c => c.UserDetailsId).OnDelete(DeleteBehavior.Restrict);

        // One clearance of each type per person in the school (EDP-53).
        builder.HasIndex(c => new { c.SchoolId, c.UserDetailsId, c.Type }).IsUnique();
        builder.HasIndex(c => new { c.CampusId, c.ExpiryDate });
    }
}
