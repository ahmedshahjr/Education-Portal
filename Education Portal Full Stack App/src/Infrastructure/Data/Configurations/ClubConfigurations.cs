using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

// Co-curricular clubs, their rosters and student achievements (EDP-62). Every one belongs to a school and a campus
// (ITenantOwned), and the tenant query filter is applied to all of them in ApplicationDbContext.

public class ClubConfiguration : IEntityTypeConfiguration<Club>
{
    public void Configure(EntityTypeBuilder<Club> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(c => c.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(c => c.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(c => c.AdvisorUserDetailsId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(c => c.Name).IsRequired().HasMaxLength(Club.NameMaxLength);
        builder.Property(c => c.Schedule).HasMaxLength(Club.ScheduleMaxLength);

        // Names are unique within a campus. This index also serves the CampusId foreign key.
        builder.HasIndex(c => new { c.CampusId, c.Name }).IsUnique();
        builder.HasIndex(c => c.SchoolId);
        builder.HasIndex(c => c.AdvisorUserDetailsId);

        builder.ToTable(t => t.HasCheckConstraint("CK_Clubs_Capacity", "\"Capacity\" BETWEEN 1 AND 500"));
    }
}

public class ClubMembershipConfiguration : IEntityTypeConfiguration<ClubMembership>
{
    public void Configure(EntityTypeBuilder<ClubMembership> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(m => m.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(m => m.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Club>().WithMany().HasForeignKey(m => m.ClubId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<StudentProfile>().WithMany().HasForeignKey(m => m.StudentProfileId).OnDelete(DeleteBehavior.Restrict);

        // A student is on a club's roster once. This index also serves the ClubId foreign key.
        builder.HasIndex(m => new { m.ClubId, m.StudentProfileId }).IsUnique();
        builder.HasIndex(m => m.StudentProfileId);
        builder.HasIndex(m => m.SchoolId);
    }
}

public class StudentAchievementConfiguration : IEntityTypeConfiguration<StudentAchievement>
{
    public void Configure(EntityTypeBuilder<StudentAchievement> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(a => a.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(a => a.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StudentProfile>().WithMany().HasForeignKey(a => a.StudentProfileId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Club>().WithMany().HasForeignKey(a => a.ClubId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(a => a.Title).IsRequired().HasMaxLength(StudentAchievement.TitleMaxLength);
        builder.Property(a => a.Remarks).HasMaxLength(StudentAchievement.RemarksMaxLength);

        builder.HasIndex(a => a.StudentProfileId);
        builder.HasIndex(a => a.ClubId);
        builder.HasIndex(a => a.SchoolId);
    }
}
