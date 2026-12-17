using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class StaffProfileConfiguration : IEntityTypeConfiguration<StaffProfile>
{
    public void Configure(EntityTypeBuilder<StaffProfile> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(s => s.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(s => s.UserDetailsId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Campus>().WithMany().HasForeignKey(s => s.CampusId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(s => s.EmployeeCode).IsRequired().HasMaxLength(StaffProfile.EmployeeCodeMaxLength);
        builder.Property(s => s.HighestQualification).HasMaxLength(StaffProfile.QualificationMaxLength);
        builder.Property(s => s.Designation).HasMaxLength(StaffProfile.DesignationMaxLength);

        // One profile per person, and one employee code per school (another school may use the same code).
        builder.HasIndex(s => new { s.SchoolId, s.UserDetailsId }).IsUnique();
        builder.HasIndex(s => new { s.SchoolId, s.EmployeeCode }).IsUnique();
    }
}
