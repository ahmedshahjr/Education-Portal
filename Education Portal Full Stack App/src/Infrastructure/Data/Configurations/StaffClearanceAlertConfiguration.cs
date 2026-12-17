using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class StaffClearanceAlertConfiguration : IEntityTypeConfiguration<StaffClearanceAlert>
{
    public void Configure(EntityTypeBuilder<StaffClearanceAlert> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(a => a.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<StaffClearance>().WithMany().HasForeignKey(a => a.StaffClearanceId).OnDelete(DeleteBehavior.Cascade);

        // One alert per clearance and expiry date (EDP-53): a second run the same day queues nothing.
        builder.HasIndex(a => new { a.StaffClearanceId, a.ExpiryDate }).IsUnique();
        builder.HasIndex(a => a.QueuedAt).HasFilter("\"SentAt\" IS NULL").HasDatabaseName("IX_StaffClearanceAlerts_Unsent");
    }
}
