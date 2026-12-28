using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class HomeroomAssignmentConfiguration : IEntityTypeConfiguration<HomeroomAssignment>
{
    public void Configure(EntityTypeBuilder<HomeroomAssignment> builder)
    {
        builder.Property(a => a.Section).HasMaxLength(HomeroomAssignment.SectionMaxLength).IsRequired();
        builder.HasOne<ClassOffering>().WithMany().HasForeignKey(a => a.ClassOfferingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(a => a.TeacherUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        // One homeroom teacher per school, campus, class offering and section.
        builder.HasIndex(a => new { a.SchoolId, a.CampusId, a.ClassOfferingId, a.Section }).IsUnique();
    }
}
