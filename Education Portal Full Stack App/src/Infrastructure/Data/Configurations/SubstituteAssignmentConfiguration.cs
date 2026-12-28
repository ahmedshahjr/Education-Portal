using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class SubstituteAssignmentConfiguration : IEntityTypeConfiguration<SubstituteAssignment>
{
    public void Configure(EntityTypeBuilder<SubstituteAssignment> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(a => a.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(a => a.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TimetableSlot>().WithMany().HasForeignKey(a => a.TimetableSlotId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(a => a.AbsentUserDetailsId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(a => a.SubstituteUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(a => a.CancelReason).HasMaxLength(SubstituteAssignment.CancelReasonMaxLength);

        // One covering substitute per lesson and day (EDP-60). A cancelled row does not count, so the lesson can be covered again.
        builder.HasIndex(a => new { a.SchoolId, a.TimetableSlotId, a.Date })
            .IsUnique()
            .HasFilter($"\"Status\" = {(int)SubstitutionStatus.Covered}");
        builder.HasIndex(a => new { a.SchoolId, a.SubstituteUserDetailsId, a.Date });
        builder.HasIndex(a => new { a.CampusId, a.Date });
    }
}
