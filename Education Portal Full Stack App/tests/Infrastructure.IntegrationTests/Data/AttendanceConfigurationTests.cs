using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The attendance tables (EDP-33): one register per course and day, one mark per student in a register, one absence alert per
/// student, guardian and day, and the remarks limit. The row-level security and the feature queries are covered by the
/// functional tests.
/// </summary>
public class AttendanceConfigurationTests
{
    [Test]
    public void ShouldAllowOneRegisterPerSectionAndDay()
    {
        var index = RegisterIndex(nameof(AttendanceRegister.SectionId));

        index.IsUnique.ShouldBeTrue();
        index.Properties.Select(p => p.Name).ShouldBe([nameof(AttendanceRegister.SchoolId), nameof(AttendanceRegister.SectionId), nameof(AttendanceRegister.Date)]);
        index.GetFilter().ShouldBe("\"SectionId\" IS NOT NULL");
    }

    [Test]
    public void ShouldKeepOneRegisterPerCourseAndDayForRegistersSavedBeforeSections()
    {
        var index = RegisterIndex(nameof(AttendanceRegister.CourseId));

        index.IsUnique.ShouldBeTrue();
        index.Properties.Select(p => p.Name).ShouldBe([nameof(AttendanceRegister.SchoolId), nameof(AttendanceRegister.CourseId), nameof(AttendanceRegister.Date)]);
    }

    [Test]
    public void ShouldAllowOneMarkPerStudentInARegister()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new AttendanceMarkConfiguration());

        var index = builder.Model.FindEntityType(typeof(AttendanceMark))!
            .GetIndexes()
            .Single(i => i.Properties.Select(p => p.Name).SequenceEqual([nameof(AttendanceMark.RegisterId), nameof(AttendanceMark.StudentUserDetailsId)]));

        index.IsUnique.ShouldBeTrue();
        builder.Model.FindEntityType(typeof(AttendanceMark))!.FindProperty(nameof(AttendanceMark.Remarks))!.GetMaxLength()
            .ShouldBe(AttendanceMark.RemarksMaxLength);
    }

    [Test]
    public void ShouldQueueOneAbsenceAlertPerStudentGuardianAndDay()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new AttendanceAbsenceAlertConfiguration());

        var index = builder.Model.FindEntityType(typeof(AttendanceAbsenceAlert))!
            .GetIndexes()
            .Single(i => i.Properties.Select(p => p.Name).SequenceEqual([
                nameof(AttendanceAbsenceAlert.SchoolId),
                nameof(AttendanceAbsenceAlert.StudentUserDetailsId),
                nameof(AttendanceAbsenceAlert.GuardianUserDetailsId),
                nameof(AttendanceAbsenceAlert.Date),
            ]));

        index.IsUnique.ShouldBeTrue();
    }

    private static Microsoft.EntityFrameworkCore.Metadata.IMutableIndex RegisterIndex(string leadingKey)
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new AttendanceRegisterConfiguration());
        return builder.Model.FindEntityType(typeof(AttendanceRegister))!.GetIndexes()
            .Single(i => i.Properties.Any(p => p.Name == leadingKey));
    }
}
