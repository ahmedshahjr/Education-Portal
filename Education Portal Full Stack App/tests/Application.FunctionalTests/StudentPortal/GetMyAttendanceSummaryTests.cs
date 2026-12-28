using EducationPortal.Application.Academics.Commands.SetSectionRoster;
using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Attendance.Commands.SaveDailyRegister;
using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.StudentPortal.Queries.GetMyAttendanceMonth;
using EducationPortal.Application.StudentPortal.Queries.GetMyAttendanceSummary;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StudentPortal;

/// <summary>
/// A student's own attendance per course (EDP-64). A student sees only the counts of their own marks, a teacher or account with no
/// student record sees nothing, and another student's marks never appear.
/// </summary>
public class GetMyAttendanceSummaryTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private sealed record Setup(EntityIds School, Guid SectionId, Guid Ali, Guid Sara, string SubmitterId, IReadOnlyDictionary<Guid, string> StudentAccounts);

    [Test]
    public async Task ShouldShowEachStudentOnlyTheirOwnCountsAndPercentage()
    {
        var setUp = await SetUpAsync("Attendance Mine", "attendance-mine.localhost");
        await TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            SectionId = setUp.SectionId,
            Date = Today,
            Marks =
            [
                new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
                new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Absent, "Unwell"),
            ],
        });

        AsStudent(setUp, setUp.Ali);
        var ali = await TestApp.SendAsync<IReadOnlyList<MySectionAttendanceDto>>(new GetMyAttendanceSummaryQuery());
        var aliCourse = ali.ShouldHaveSingleItem();
        aliCourse.SectionId.ShouldBe(setUp.SectionId);
        aliCourse.Counts.Present.ShouldBe(1);
        aliCourse.Counts.Absent.ShouldBe(0);
        aliCourse.Counts.Percentage.ShouldBe(100m);

        AsStudent(setUp, setUp.Sara);
        var sara = await TestApp.SendAsync<IReadOnlyList<MySectionAttendanceDto>>(new GetMyAttendanceSummaryQuery());
        var saraCourse = sara.ShouldHaveSingleItem();
        saraCourse.Counts.Absent.ShouldBe(1);
        saraCourse.Counts.Present.ShouldBe(0);
        saraCourse.Counts.Percentage.ShouldBe(0m);
    }

    [Test]
    public async Task ShouldReturnNothingForAnAccountThatIsNotAStudent()
    {
        var setUp = await SetUpAsync("Attendance Not Student", "attendance-not-student.localhost");
        await TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            SectionId = setUp.SectionId,
            Date = Today,
            Marks =
            [
                new AttendanceMarkInput(setUp.Ali, AttendanceStatus.Present, null),
                new AttendanceMarkInput(setUp.Sara, AttendanceStatus.Present, null),
            ],
        });
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);

        (await TestApp.SendAsync<IReadOnlyList<MySectionAttendanceDto>>(new GetMyAttendanceSummaryQuery())).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseTheSummaryWhenTheAttendanceModuleIsOff()
    {
        var setUp = await SetUpAsync("Attendance No Module", "attendance-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);
        AsStudent(setUp, setUp.Ali);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<MySectionAttendanceDto>>(new GetMyAttendanceSummaryQuery()));
        refused.ModuleCode.ShouldBe(ModuleCode.Attendance);
    }

    [Test]
    public async Task ShouldListOnlyTheStudentsOwnDaysOfTheMonthWithTheMonthsPercentage()
    {
        var setUp = await SetUpAsync("Attendance Month", "attendance-month.localhost");
        await SaveAsync(setUp, new DateOnly(2026, 10, 31), (setUp.Ali, AttendanceStatus.Late), (setUp.Sara, AttendanceStatus.Present));
        await SaveAsync(setUp, new DateOnly(2026, 11, 5), (setUp.Ali, AttendanceStatus.Present), (setUp.Sara, AttendanceStatus.Absent));
        await SaveAsync(setUp, new DateOnly(2026, 11, 30), (setUp.Ali, AttendanceStatus.Absent), (setUp.Sara, AttendanceStatus.Present));
        await SaveAsync(setUp, new DateOnly(2026, 12, 1), (setUp.Ali, AttendanceStatus.Present), (setUp.Sara, AttendanceStatus.Present));

        AsStudent(setUp, setUp.Ali);
        var november = await TestApp.SendAsync<MyAttendanceMonthDto>(new GetMyAttendanceMonthQuery { Year = 2026, Month = 11 });

        november.Days.Select(d => (d.Date, d.Status)).ShouldBe([(new DateOnly(2026, 11, 5), AttendanceStatus.Present), (new DateOnly(2026, 11, 30), AttendanceStatus.Absent)]);
        november.Days.ShouldAllBe(d => d.SectionId == setUp.SectionId);
        november.Counts.Present.ShouldBe(1);
        november.Counts.Absent.ShouldBe(1);
        november.Counts.Percentage.ShouldBe(50m);
    }

    [Test]
    public async Task ShouldReturnAnEmptyMonthForAnAccountThatIsNotAStudent()
    {
        var setUp = await SetUpAsync("Attendance Month Not Student", "attendance-month-not-student.localhost");
        await SaveAsync(setUp, new DateOnly(2026, 11, 5), (setUp.Ali, AttendanceStatus.Present), (setUp.Sara, AttendanceStatus.Present));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);

        var month = await TestApp.SendAsync<MyAttendanceMonthDto>(new GetMyAttendanceMonthQuery { Year = 2026, Month = 11 });

        month.Days.ShouldBeEmpty();
        month.Counts.Percentage.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseTheMonthWhenTheAttendanceModuleIsOff()
    {
        var setUp = await SetUpAsync("Attendance Month No Module", "attendance-month-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);
        AsStudent(setUp, setUp.Ali);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<MyAttendanceMonthDto>(new GetMyAttendanceMonthQuery { Year = 2026, Month = 11 }));
        refused.ModuleCode.ShouldBe(ModuleCode.Attendance);
    }

    [Test]
    public async Task ShouldRefuseAMonthThatIsNotAMonth()
    {
        var setUp = await SetUpAsync("Attendance Month Invalid", "attendance-month-invalid.localhost");
        AsStudent(setUp, setUp.Ali);

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<MyAttendanceMonthDto>(new GetMyAttendanceMonthQuery { Year = 2026, Month = 13 }));
    }

    private static Task SaveAsync(Setup setUp, DateOnly date, params (Guid StudentId, AttendanceStatus Status)[] marks) =>
        TestApp.SendAsync(new SaveDailyRegisterCommand
        {
            SectionId = setUp.SectionId,
            Date = date,
            Marks = marks.Select(m => new AttendanceMarkInput(m.StudentId, m.Status, null)).ToList(),
        });

    private static void AsStudent(Setup setUp, Guid studentPublicId) =>
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[studentPublicId], [Roles.Administrator]);

    private static async Task<Setup> SetUpAsync(string name, string domain, ModuleCode[]? modules = null)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, modules ?? [ModuleCode.Attendance, ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var section = Section.Create(school.Id, campusId, offering.Id, "A");
        await TestApp.AddAsync(section);

        var submitterId = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);

        var ali = await StudentPortalFixtures.AdmitAndEnrolAsync("Ali", offering.PublicId);
        var sara = await StudentPortalFixtures.AdmitAndEnrolAsync("Sara", offering.PublicId);
        await TestApp.SendAsync(new SetSectionRosterCommand { SectionId = section.PublicId, StudentIds = [ali, sara] });
        var accounts = new Dictionary<Guid, string>
        {
            [ali] = await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, domain, "ali", ali),
            [sara] = await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, domain, "sara", sara),
        };

        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);
        return new Setup(school, section.PublicId, ali, sara, submitterId, accounts);
    }

}
