using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class AttendanceRegisterConfiguration : IEntityTypeConfiguration<AttendanceRegister>
{
    public void Configure(EntityTypeBuilder<AttendanceRegister> builder)
    {
        builder.HasOne<Course>().WithMany().HasForeignKey(r => r.CourseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Section>().WithMany().HasForeignKey(r => r.SectionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Campus>().WithMany().HasForeignKey(r => r.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(r => r.MarkedByUserDetailsId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(r => r.LockedByUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        // One register per section and day (EDP-33): a second save updates the first one. Registers saved before sections have no
        // section, so the index covers only the rows that have one.
        builder.HasIndex(r => new { r.SchoolId, r.SectionId, r.Date }).IsUnique().HasFilter("\"SectionId\" IS NOT NULL");

        // Registers saved before sections are still unique per course and day.
        builder.HasIndex(r => new { r.SchoolId, r.CourseId, r.Date }).IsUnique().HasFilter("\"CourseId\" IS NOT NULL");
    }
}

public class AttendanceMarkConfiguration : IEntityTypeConfiguration<AttendanceMark>
{
    public void Configure(EntityTypeBuilder<AttendanceMark> builder)
    {
        builder.Property(m => m.Remarks).HasMaxLength(AttendanceMark.RemarksMaxLength);
        builder.HasOne<AttendanceRegister>().WithMany().HasForeignKey(m => m.RegisterId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(m => m.StudentUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.RegisterId, m.StudentUserDetailsId }).IsUnique();
    }
}

public class AttendanceAbsenceAlertConfiguration : IEntityTypeConfiguration<AttendanceAbsenceAlert>
{
    public void Configure(EntityTypeBuilder<AttendanceAbsenceAlert> builder)
    {
        builder.HasOne<Campus>().WithMany().HasForeignKey(a => a.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(a => a.StudentUserDetailsId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(a => a.GuardianUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        // One alert per student, guardian and day, so saving an absence twice queues one alert (EDP-33).
        builder.HasIndex(a => new { a.SchoolId, a.StudentUserDetailsId, a.GuardianUserDetailsId, a.Date }).IsUnique();
    }
}

public class AttendanceCorrectionAuditConfiguration : IEntityTypeConfiguration<AttendanceCorrectionAudit>
{
    public void Configure(EntityTypeBuilder<AttendanceCorrectionAudit> builder)
    {
        builder.Property(a => a.Reason).HasMaxLength(AttendanceCorrectionAudit.ReasonMaxLength);
        builder.HasOne<AttendanceRegister>().WithMany().HasForeignKey(a => a.RegisterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Campus>().WithMany().HasForeignKey(a => a.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(a => a.StudentUserDetailsId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(a => a.ChangedByUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        // The history of one register, read in order of the change (EDP-34).
        builder.HasIndex(a => new { a.SchoolId, a.RegisterId, a.ChangedAt });
    }
}

public class AttendanceRegisterLockChangeConfiguration : IEntityTypeConfiguration<AttendanceRegisterLockChange>
{
    public void Configure(EntityTypeBuilder<AttendanceRegisterLockChange> builder)
    {
        builder.Property(a => a.Reason).HasMaxLength(AttendanceRegisterLockChange.ReasonMaxLength);
        builder.HasOne<AttendanceRegister>().WithMany().HasForeignKey(a => a.RegisterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Campus>().WithMany().HasForeignKey(a => a.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(a => a.ChangedByUserDetailsId).OnDelete(DeleteBehavior.Restrict);

        // The lock history of one register, read in order of the change (EDP-34).
        builder.HasIndex(a => new { a.SchoolId, a.RegisterId, a.ChangedAt });
    }
}
