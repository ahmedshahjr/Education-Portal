using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.TeacherPortal;

/// <summary>
/// "My Teaching Day": a teacher sees only the lessons of their own courses for the day, and an account with no linked person sees
/// nothing (SEC-AUTHZ-04). Another school's lessons never show (SEC-AUTHZ-03).
/// </summary>
public class MyTeachingDayTests : TestBase
{
    private const string Domain = "my-day.localhost";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static Weekday Today() => (Weekday)((((int)DateTime.UtcNow.DayOfWeek) + 6) % 7 + 1);

    private sealed record SlotRead(Guid Id, Guid CourseId, string CourseName, Weekday Day, string Start, string End, Guid? CampusId, string? Room, ClassLevel? Level, string? AcademicYear, bool IsSubstituteCover);

    [Test]
    public async Task ShouldShowTheTeachersOwnLessonsOfTheDayOnly()
    {
        var school = await TestApp.AddSchoolAsync("My Day School", Domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Timetable]);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Ali", UserType.Teacher, null);
        var other = UserDetails.Create(school.Id, "Bilal", null, "Khan", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        await TestApp.AddAsync(other);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var mine = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusId);
        var theirs = Course.Create(school.Id, offering.Id, "Science", other.Id, campusId);
        await TestApp.AddAsync(mine);
        await TestApp.AddAsync(theirs);
        await TestApp.AddAsync(TimetableSlot.Create(school.Id, mine.Id, campusId, Today(), new TimeOnly(9, 0), new TimeOnly(10, 0), "Room 2"));
        await TestApp.AddAsync(TimetableSlot.Create(school.Id, theirs.Id, campusId, Today(), new TimeOnly(11, 0), new TimeOnly(12, 0), null));

        var session = await SignInAsTeacherAsync(school.Id, Domain, teacher.Id, campusId, "teacher-day@my-day.local");

        using var response = await session.GetAsync("/api/TeacherPortal/my-day");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var lessons = (await response.Content.ReadFromJsonAsync<List<SlotRead>>(Json))!;
        lessons.Select(l => (l.CourseName, l.Room, l.IsSubstituteCover)).ShouldBe([("Math", "Room 2", false)]);
    }

    [Test]
    public async Task ShouldShowTheLessonsICoverTodayFlaggedAsCoverWithTheirClass()
    {
        var school = await TestApp.AddSchoolAsync("Cover Day School", "cover-day.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Timetable]);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Ali", UserType.Teacher, null);
        var absent = UserDetails.Create(school.Id, "Bilal", null, "Khan", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        await TestApp.AddAsync(absent);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var mine = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusId);
        var theirs = Course.Create(school.Id, offering.Id, "Science", absent.Id, campusId);
        await TestApp.AddAsync(mine);
        await TestApp.AddAsync(theirs);
        await TestApp.AddAsync(TimetableSlot.Create(school.Id, mine.Id, campusId, Today(), new TimeOnly(9, 0), new TimeOnly(10, 0), "Room 2"));
        var covered = TimetableSlot.Create(school.Id, theirs.Id, campusId, Today(), new TimeOnly(11, 0), new TimeOnly(12, 0), null);
        await TestApp.AddAsync(covered);
        await TestApp.AddAsync(SubstituteAssignment.Assign(school.Id, campusId, covered.Id, DateOnly.FromDateTime(DateTime.UtcNow), absent.Id, teacher.Id));

        var session = await SignInAsTeacherAsync(school.Id, "cover-day.localhost", teacher.Id, campusId, "cover-day@cover-day.local");

        using var response = await session.GetAsync("/api/TeacherPortal/my-day");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var lessons = (await response.Content.ReadFromJsonAsync<List<SlotRead>>(Json))!;
        lessons.Select(l => (l.CourseName, l.IsSubstituteCover, l.Level, l.AcademicYear))
            .ShouldBe([("Math", false, ClassLevel.Class1, "2026-27"), ("Science", true, ClassLevel.Class1, "2026-27")]);
    }

    [Test]
    public async Task ShouldShowNothingToAnAccountWithNoLinkedPerson()
    {
        var school = await TestApp.AddSchoolAsync("Unlinked Day School", "unlinked-day.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Timetable]);

        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var session = await SignInAsTeacherAsync(school.Id, "unlinked-day.localhost", null, campusId, "unlinked-day@unlinked-day.local");

        using var response = await session.GetAsync("/api/TeacherPortal/my-day");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<List<SlotRead>>(Json))!.ShouldBeEmpty();
    }

    [TestCase(UserType.Student)]
    [TestCase(UserType.Parent)]
    public async Task ShouldRefuseAFamilyAccount(UserType userType)
    {
        var school = await TestApp.AddSchoolAsync("Family Day School", "family-day.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Timetable]);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var person = UserDetails.Create(school.Id, "Hira", null, "Ahmed", userType, null);
        await TestApp.AddAsync(person);
        var session = await SignInAsTeacherAsync(school.Id, "family-day.localhost", person.Id, campusId, "family-day@family-day.local");

        using var response = await session.GetAsync("/api/TeacherPortal/my-day");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    /// <summary>An account with the Timetable view right, linked to the teacher person, signed in on the school's domain.</summary>
    private static async Task<HttpSession> SignInAsTeacherAsync(int schoolId, string domain, int? personId, int campusId, string email)
    {
        var userId = await TestApp.RunAsUserAsync(schoolId, email, TestApp.AdministratorPassword, []);
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "Timetable teacher");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();
        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Timetable);
        var campus = await context.Campuses.SingleAsync(c => c.Id == campusId);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, false, true, false, false, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        if (personId is { } linked)
        {
            context.UserCampuses.Add(UserCampus.Create(schoolId, linked, campusId));
        }

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = personId;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();

        var session = TestHttp.CreateDevelopmentSession(domain);
        using var response = await session.SignInAsync(email, TestApp.AdministratorPassword);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return session;
    }
}
