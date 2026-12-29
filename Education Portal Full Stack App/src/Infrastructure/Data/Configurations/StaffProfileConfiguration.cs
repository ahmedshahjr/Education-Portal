using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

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

        builder.Property(s => s.RegionalStaffIdEncrypted).HasMaxLength(StaffProfile.EncryptedValueMaxLength);
        builder.Property(s => s.RegionalStaffIdLast4).HasMaxLength(4);
        builder.Property(s => s.IbanEncrypted).HasMaxLength(StaffProfile.EncryptedValueMaxLength);
        builder.Property(s => s.IbanLast4).HasMaxLength(4);
        builder.Property(s => s.IbanBlindIndex).HasMaxLength(StaffProfile.BlindIndexLength);
        builder.Property(s => s.RegionalStaffIdBlindIndex).HasMaxLength(StaffProfile.BlindIndexLength);
        builder.Property(s => s.MonthlySalary).HasPrecision(18, 2);
        builder.Property(s => s.MonthlyAllowance).HasPrecision(18, 2);

        // One bank account per school: two staff members cannot share an IBAN (the blind index, not the account, is indexed).
        builder.HasIndex(s => new { s.SchoolId, s.IbanBlindIndex })
            .IsUnique()
            .HasFilter("\"IbanBlindIndex\" IS NOT NULL");

        // One regional staff id per school, checked on its blind index.
        builder.HasIndex(s => new { s.SchoolId, s.RegionalStaffIdBlindIndex })
            .IsUnique()
            .HasFilter("\"RegionalStaffIdBlindIndex\" IS NOT NULL");

        // One attendance device number per school.
        builder.Property(s => s.BiometricPin).HasMaxLength(StaffProfile.BiometricPinMaxLength);
        builder.Property(s => s.Certifications).HasMaxLength(StaffProfile.CertificationsMaxLength);
        builder.HasIndex(s => new { s.SchoolId, s.BiometricPin })
            .IsUnique()
            .HasFilter("\"BiometricPin\" IS NOT NULL");

        // One profile per person, and one employee code per school (another school may use the same code).
        builder.HasIndex(s => new { s.SchoolId, s.UserDetailsId }).IsUnique();
        builder.HasIndex(s => new { s.SchoolId, s.EmployeeCode }).IsUnique();

        // Stored as the enum numbers in an integer array (ADR-008).
        builder.Property<List<ClassLevel>>("_eligibleGradeLevels")
            .HasColumnName("EligibleGradeLevels")
            .HasColumnType("integer[]")
            .HasDefaultValueSql("'{}'::integer[]")
            .HasConversion(
                new ValueConverter<List<ClassLevel>, int[]>(
                    levels => levels.Select(l => (int)l).ToArray(),
                    values => values.Select(v => (ClassLevel)v).ToList()),
                new ValueComparer<List<ClassLevel>>(
                    (a, b) => a!.SequenceEqual(b!),
                    levels => levels.Aggregate(0, (hash, level) => HashCode.Combine(hash, level)),
                    levels => levels.ToList()))
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Stored as the enum numbers in an integer array, like the eligible grade levels (ADR-008).
        builder.Property<List<TeachingSubject>>("_subjectSpecialisations")
            .HasColumnName("SubjectSpecialisations")
            .HasColumnType("integer[]")
            .HasDefaultValueSql("'{}'::integer[]")
            .HasConversion(
                new ValueConverter<List<TeachingSubject>, int[]>(
                    subjects => subjects.Select(l => (int)l).ToArray(),
                    values => values.Select(v => (TeachingSubject)v).ToList()),
                new ValueComparer<List<TeachingSubject>>(
                    (a, b) => a!.SequenceEqual(b!),
                    subjects => subjects.Aggregate(0, (hash, subject) => HashCode.Combine(hash, subject)),
                    subjects => subjects.ToList()))
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
