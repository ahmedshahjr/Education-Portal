using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Application.Timetable.Queries.GetMyTeachingDay;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPortal.Application.FunctionalTests.Timetable;

/// <summary>
/// My Teaching Day (EDP-63): a teacher sees only the lessons of the courses they teach, on that day of the week. An account with no
/// linked person sees none, another school's lessons never show, and the module must be on (SEC-AUTHZ-03, ADR-012).
/// </summary>
public class MyTeachingDayTests : TestBase
{
    private const string Domain = "my-teaching-day.localhost";
    private const string OtherDomain = "other-teaching-day.localhost";

    /// <summary>A Monday, so the lessons on it are the ones the day shows.</summary>
    private static readonly DateOnly Monday = new(2027, 1, 4);

    [Test]
    public async Task ShouldListOnlyTheLessonsOfTheCoursesThePersonTeachesOnThatDay()
    {
        var school = await TestApp.AddSchoolAsync("My Day School", Domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Timetable]);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Ali", UserType.Teacher, null);
        var otherTeacher = UserDetails.Create(school.Id, "Omar", null, "Khan", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        await TestApp.AddAsync(otherTeacher);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var mine = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusId);
        var theirs = Course.Create(school.Id, offering.Id, "Science", otherTeacher.Id, campusId);
        await TestApp.AddAsync(mine);
        await TestApp.AddAsync(theirs);
        await TestApp.AddAsync(TimetableSlot.Create(school.Id, mine.Id, campusId, Weekday.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0), "Room 1"));
        await TestApp.AddAsync(TimetableSlot.Create(school.Id, mine.Id, campusId, Weekday.Tuesday, new TimeOnly(9, 0), new TimeOnly(10, 0), null));
        await TestApp.AddAsync(TimetableSlot.Create(school.Id, theirs.Id, campusId, Weekday.Monday, new TimeOnly(11, 0), new TimeOnly(12, 0), null));

        var accountId = await CreateAccountForPersonAsync(school.Id, teacher.PublicId, "sara@my-teaching-day.localhost");
        TestApp.RunAsExistingUser(school.Id, accountId, [Roles.Administrator]);

        var lessons = await TestApp.SendAsync<IReadOnlyList<TimetableSlotDto>>(new GetMyTeachingDayQuery { Date = Monday });

        lessons.Select(l => (l.CourseName, l.Day, l.Room)).ShouldBe([("Math", Weekday.Monday, "Room 1")]);
    }

    [Test]
    public async Task ShouldListNothingForAnAccountWithNoLinkedPerson()
    {
        var school = await TestApp.AddSchoolAsync("No Person School", "no-person-teaching-day.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Timetable]);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Ali", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var course = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusId);
        await TestApp.AddAsync(course);
        await TestApp.AddAsync(TimetableSlot.Create(school.Id, course.Id, campusId, Weekday.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0), null));

        var accountId = await TestApp.RunAsUserAsync(school.Id, "admin@no-person-teaching-day.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, accountId, [Roles.Administrator]);

        var lessons = await TestApp.SendAsync<IReadOnlyList<TimetableSlotDto>>(new GetMyTeachingDayQuery { Date = Monday });

        lessons.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldNotListTheLessonsOfAnotherSchool()
    {
        var first = await TestApp.AddSchoolAsync("First Day School", Domain);
        await TestApp.SubscribeAsync(first.Id, [ModuleCode.Timetable]);
        var second = await TestApp.AddSchoolAsync("Second Day School", OtherDomain);
        await TestApp.SubscribeAsync(second.Id, [ModuleCode.Timetable]);
        var campusId = await TestApp.MainCampusIdAsync(first.Id);
        var teacher = UserDetails.Create(first.Id, "Sara", null, "Ali", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var offering = ClassOffering.Create(first.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var course = Course.Create(first.Id, offering.Id, "Math", teacher.Id, campusId);
        await TestApp.AddAsync(course);
        await TestApp.AddAsync(TimetableSlot.Create(first.Id, course.Id, campusId, Weekday.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0), null));

        var accountId = await CreateAccountForPersonAsync(first.Id, teacher.PublicId, "sara@first-day.localhost");
        TestApp.RunAsExistingUser(second.Id, accountId, [Roles.Administrator]);

        var lessons = await TestApp.SendAsync<IReadOnlyList<TimetableSlotDto>>(new GetMyTeachingDayQuery { Date = Monday });

        lessons.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseTheTeachingDayWhenTheTimetableModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("No Timetable Day School", "no-timetable-day.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Exams]);
        var accountId = await TestApp.RunAsUserAsync(school.Id, "admin@no-timetable-day.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, accountId, [Roles.Administrator]);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<TimetableSlotDto>>(new GetMyTeachingDayQuery { Date = Monday }));
    }

    /// <summary>Creates the login account of a person of the school, as staff do, and returns its id.</summary>
    private static async Task<string> CreateAccountForPersonAsync(int schoolId, Guid person, string email)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var internalId = await context.UserDetails.Where(u => u.PublicId == person).Select(u => u.Id).SingleAsync();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var (result, userId) = await identity.CreatePersonAccountAsync(schoolId, internalId, email, TestApp.AdministratorPassword);
        result.Succeeded.ShouldBeTrue();
        return userId;
    }
}
