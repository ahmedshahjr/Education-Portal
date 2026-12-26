using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class ClubConfiguration : IEntityTypeConfiguration<Club>
{
    public void Configure(EntityTypeBuilder<Club> builder)
    {
        builder.Property(c => c.Name).HasMaxLength(Club.NameMaxLength);
        builder.Property(c => c.Description).HasMaxLength(Club.DescriptionMaxLength);
        builder.Property(c => c.SeatCapacity).IsRequired();
        builder.Property(c => c.RosterVersion).IsConcurrencyToken();
        builder.Property(c => c.Schedule).HasMaxLength(Club.ScheduleMaxLength);
        builder.Property(c => c.IsActive).IsRequired();
        builder.HasOne<StaffProfile>().WithMany().HasForeignKey(c => c.FacultyAdvisorStaffProfileId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Campus>().WithMany().HasForeignKey(c => c.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(c => new { c.SchoolId, c.CampusId, c.Name });
    }
}

public class ClubMembershipConfiguration : IEntityTypeConfiguration<ClubMembership>
{
    public void Configure(EntityTypeBuilder<ClubMembership> builder)
    {
        builder.HasOne<Club>().WithMany().HasForeignKey(m => m.ClubId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(m => m.StudentUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        // One membership per student and club.
        builder.HasIndex(m => new { m.SchoolId, m.ClubId, m.StudentUserDetailsId }).IsUnique();
    }
}

public class ClubJoinRequestConfiguration : IEntityTypeConfiguration<ClubJoinRequest>
{
    public void Configure(EntityTypeBuilder<ClubJoinRequest> builder)
    {
        builder.HasOne<Club>().WithMany().HasForeignKey(r => r.ClubId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(r => r.StudentUserDetailsId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(r => r.IsApproved).IsRequired();

        // At most one pending request per student and club; decided requests stay as history.
        builder.HasIndex(r => new { r.SchoolId, r.ClubId, r.StudentUserDetailsId })
            .IsUnique()
            .HasFilter("\"DecidedAt\" IS NULL");
    }
}
