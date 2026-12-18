using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class StaffSalaryChangeConfiguration : IEntityTypeConfiguration<StaffSalaryChange>
{
    public void Configure(EntityTypeBuilder<StaffSalaryChange> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(c => c.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(c => c.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StaffProfile>().WithMany().HasForeignKey(c => c.StaffProfileId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(c => c.Amount).HasPrecision(18, 2);
        builder.Property(c => c.DecidedBy).HasMaxLength(450);

        // Used to find a pending request quickly for one staff member.
        builder.HasIndex(c => new { c.StaffProfileId, c.Status });
    }
}
