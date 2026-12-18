using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class StaffAttendanceConfiguration : IEntityTypeConfiguration<StaffAttendance>
{
    public void Configure(EntityTypeBuilder<StaffAttendance> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(a => a.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(a => a.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(a => a.UserDetailsId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(a => a.Remarks).HasMaxLength(StaffAttendance.RemarksMaxLength);

        // One row per person per day in the school (EDP-56).
        builder.HasIndex(a => new { a.SchoolId, a.UserDetailsId, a.Date }).IsUnique();
        builder.HasIndex(a => new { a.CampusId, a.Date });
    }
}
