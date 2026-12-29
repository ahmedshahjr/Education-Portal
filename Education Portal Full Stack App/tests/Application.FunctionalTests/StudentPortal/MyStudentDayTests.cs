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

namespace EducationPortal.Application.FunctionalTests.StudentPortal;

/// <summary>
/// "My student day" (EDP-64): a student sees only the lessons of the classes they are enrolled in, and an account with no linked
/// person sees nothing (SEC-AUTHZ-04). Another school's lessons never show (SEC-AUTHZ-03).
/// </summary>
public class MyStudentDayTests : TestBase
{
    private const string Domain = "my-student-day.localhost";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static Weekday Today() => (Weekday)((((int)DateTime.UtcNow.DayOfWeek) + 6) % 7 + 1);

    private sealed record SlotRead(Guid Id, Guid CourseId, string CourseName, string TeacherName, Weekday Day, string Start, string End, Guid? CampusId, string? Room);

    [Test]
    public async Task ShouldShowTheLessonsOfTheStudentsEnrolledClassesOnly()
    {
        var school = await TestApp.AddSchoolAsync("My Student Day School", Domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Timetable]);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Ali", UserType.Teacher, null);
        var student = UserDetails.Create(school.Id, "Hira", null, "Ahmed", UserType.Student, null);
        await TestApp.AddAsync(teacher);
        await TestApp.AddAsync(student);
        var enrolledClass = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        var otherClass = ClassOffering.Create(school.Id, campusId, ClassLevel.Class2, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(enrolledClass);
        await TestApp.AddAsync(otherClass);
        await TestApp.AddAsync(Enrolment.Create(school.Id, student.Id, enrolledClass.Id));
        var math = Course.Create(school.Id, enrolledClass.Id, "Math", teacher.Id, campusId);
        var science = Course.Create(school.Id, otherClass.Id, "Science", teacher.Id, campusId);
        await TestApp.AddAsync(math);
        await TestApp.AddAsync(science);
        await TestApp.AddAsync(TimetableSlot.Create(school.Id, math.Id, campusId, Today(), new TimeOnly(9, 0), new TimeOnly(10, 0), "Room 2"));
        await TestApp.AddAsync(TimetableSlot.Create(school.Id, science.Id, campusId, Today(), new TimeOnly(11, 0), new TimeOnly(12, 0), null));

        var session = await SignInAsStudentAsync(school.Id, Domain, student.Id, campusId, "student-day@my-student-day.local");

        using var response = await session.GetAsync("/api/StudentPortal/my-day");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var lessons = (await response.Content.ReadFromJsonAsync<List<SlotRead>>(Json))!;
        lessons.Select(l => (l.CourseName, l.TeacherName, l.Room)).ShouldBe([("Math", "Sara Ali", "Room 2")]);
    }

    [Test]
    public async Task ShouldRefuseAnAccountWithNoLinkedPerson()
    {
        var school = await TestApp.AddSchoolAsync("Unlinked Student Day School", "unlinked-student-day.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Timetable]);

        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var session = await SignInAsStudentAsync(school.Id, "unlinked-student-day.localhost", null, campusId, "unlinked-student-day@unlinked-student-day.local");

        using var response = await session.GetAsync("/api/StudentPortal/my-day");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [TestCase(UserType.Teacher)]
    [TestCase(UserType.Parent)]
    [TestCase(UserType.Staff)]
    public async Task ShouldRefuseAPersonWhoIsNotAStudent(UserType userType)
    {
        var school = await TestApp.AddSchoolAsync("Not A Student School", "not-a-student.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Timetable]);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var person = UserDetails.Create(school.Id, "Omar", null, "Shah", userType, null);
        await TestApp.AddAsync(person);
        var session = await SignInAsStudentAsync(school.Id, "not-a-student.localhost", person.Id, campusId, "not-a-student@not-a-student.local");

        using var response = await session.GetAsync("/api/StudentPortal/my-day");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    /// <summary>An account with the Timetable view right, linked to the student person, signed in on the school's domain.</summary>
    private static async Task<HttpSession> SignInAsStudentAsync(int schoolId, string domain, int? personId, int campusId, string email)
    {
        var userId = await TestApp.RunAsUserAsync(schoolId, email, TestApp.AdministratorPassword, []);
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "Timetable student");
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
