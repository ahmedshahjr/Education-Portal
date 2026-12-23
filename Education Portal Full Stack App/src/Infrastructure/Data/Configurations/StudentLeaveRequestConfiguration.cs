using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class StudentLeaveRequestConfiguration : IEntityTypeConfiguration<StudentLeaveRequest>
{
    public void Configure(EntityTypeBuilder<StudentLeaveRequest> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(r => r.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(r => r.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(r => r.StudentUserDetailsId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(r => r.RequestedByUserDetailsId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(r => r.DecidedByUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(r => r.Reason).HasMaxLength(StudentLeaveRequest.ReasonMaxLength).IsRequired();
        builder.Property(r => r.DecisionRemarks).HasMaxLength(StudentLeaveRequest.DecisionRemarksMaxLength);

        builder.HasIndex(r => new { r.SchoolId, r.StudentUserDetailsId, r.StartDate });
    }
}
