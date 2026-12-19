using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.StudentPortal.Queries.GetMyTimetable;
using EducationPortal.Application.Timetable.Commands.CreateTimetableSlot;
using EducationPortal.Application.Timetable.Common;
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
/// A student's own timetable (EDP-64). A student sees the lessons of the courses they are enrolled in and no other course's lessons.
/// An account that is not a student's sees nothing.
/// </summary>
public class GetMyTimetableTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Test]
    public async Task ShouldShowAStudentTheLessonsOfTheirOwnCourses()
    {
        var setUp = await SetUpAsync("Student Timetable", "student-timetable.localhost");
        await TestApp.SendAsync<Guid>(new CreateTimetableSlotCommand
        {
            CourseId = setUp.CourseId,
            Day = Weekday.Monday,
            Start = new TimeOnly(9, 0),
            End = new TimeOnly(10, 0),
            CampusId = setUp.CampusPublicId,
            Room = "Room 4",
        });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        var lessons = await TestApp.SendAsync<IReadOnlyList<TimetableSlotDto>>(new GetMyTimetableQuery());

        var lesson = lessons.ShouldHaveSingleItem();
        lesson.CourseName.ShouldBe("Math");
        lesson.Room.ShouldBe("Room 4");
    }

    [Test]
    public async Task ShouldReturnNothingForAnAccountThatIsNotAStudent()
    {
        var setUp = await SetUpAsync("Timetable Not Student", "timetable-not-student.localhost");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.PrincipalId, [Roles.Administrator]);

        (await TestApp.SendAsync<IReadOnlyList<TimetableSlotDto>>(new GetMyTimetableQuery())).ShouldBeEmpty();
    }

    private sealed record Setup(EntityIds School, Guid CampusPublicId, Guid CourseId, Guid Ali, string PrincipalId, IReadOnlyDictionary<Guid, string> StudentAccounts);

    private static async Task<Setup> SetUpAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Timetable, ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var course = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusId);
        await TestApp.AddAsync(course);

        var principalId = await TestApp.RunAsUserAsync(school.Id, $"principal@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        var ali = await AdmitAndEnrolAsync("Ali", offering.PublicId);
        var accounts = new Dictionary<Guid, string> { [ali] = await CreateStudentAccountAsync(school.Id, domain, "ali", ali) };
        TestApp.RunAsExistingUser(school.Id, principalId, [Roles.Administrator]);

        return new Setup(school, await CampusPublicIdAsync(campusId), course.PublicId, ali, principalId, accounts);
    }

    private static async Task<string> CreateStudentAccountAsync(int schoolId, string domain, string login, Guid studentPublicId)
    {
        var accountId = await TestApp.RunAsUserAsync(schoolId, $"{login}@{domain}", TestApp.AdministratorPassword, []);
        int personId;
        using (var lookup = FunctionalTestSetup.SetupScopeFactory.CreateScope())
        {
            TestApp.SetTenant(lookup.ServiceProvider, TestApp.Resolve(schoolId));
            var context = lookup.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            personId = await context.UserDetails.Where(u => u.PublicId == studentPublicId).Select(u => u.Id).SingleAsync();
        }

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(accountId) ?? throw new InvalidOperationException("The account was not created.");
        user.UserDetailsId = personId;
        (await userManager.UpdateAsync(user)).Succeeded.ShouldBeTrue();
        return accountId;
    }

    private static async Task<Guid> CampusPublicIdAsync(int campusId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.Id == campusId).Select(c => c.PublicId).SingleAsync();
    }

    private static async Task<Guid> AdmitAndEnrolAsync(string firstName, Guid classOfferingId)
    {
        var student = await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
        {
            FirstName = firstName,
            LastName = "Khan",
            DateOfBirth = new DateOnly(2015, 4, 1),
            Gender = Gender.Female,
            FatherName = "Test Father",
            Nationality = "Pakistani",
            Address = "1 Test Road",
            City = "Lahore",
            ClassApplied = "Class 1",
            GuardianPhone = "+15555550100",
            AdmissionDate = Today,
        });
        await TestApp.SendAsync(new EnrolStudentCommand { StudentId = student, ClassOfferingId = classOfferingId });
        return student;
    }
}
