using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class LeaveApplicationConfiguration : IEntityTypeConfiguration<LeaveApplication>
{
    public void Configure(EntityTypeBuilder<LeaveApplication> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(a => a.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(a => a.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(a => a.UserDetailsId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(a => a.Reason).HasMaxLength(LeaveApplication.ReasonMaxLength).IsRequired();
        builder.Property(a => a.DecisionRemarks).HasMaxLength(LeaveApplication.DecisionRemarksMaxLength);
        builder.Property(a => a.CancellationReason).HasMaxLength(LeaveApplication.DecisionRemarksMaxLength);

        builder.HasIndex(a => new { a.CampusId, a.StartDate });
        builder.HasIndex(a => new { a.SchoolId, a.UserDetailsId, a.StartDate });
    }
}
