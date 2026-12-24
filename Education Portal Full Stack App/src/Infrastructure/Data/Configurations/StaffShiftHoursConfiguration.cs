using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class StaffShiftHoursConfiguration : IEntityTypeConfiguration<StaffShiftHours>
{
    public void Configure(EntityTypeBuilder<StaffShiftHours> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(h => h.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(h => h.CampusId).OnDelete(DeleteBehavior.Restrict);

        // One set of hours per shift on each campus (EDP-56).
        builder.HasIndex(h => new { h.SchoolId, h.CampusId, h.Shift }).IsUnique();
    }
}
