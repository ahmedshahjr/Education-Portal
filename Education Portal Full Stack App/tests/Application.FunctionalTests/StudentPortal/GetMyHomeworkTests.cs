using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Homework.Commands.PublishAssignment;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.StudentPortal.Queries.GetMyHomework;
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
/// A student's homework (EDP-64). A student sees the assignments of the classes they are enrolled in, never another class's, and a
/// school without the LMS module refuses the request.
/// </summary>
public class GetMyHomeworkTests : TestBase
{
    private static readonly DateTimeOffset Published = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private sealed record Setup(EntityIds School, Guid EnrolledCourseId, Guid OtherCourseId, Guid CampusId, Guid Ali, string SubmitterId, IReadOnlyDictionary<Guid, string> StudentAccounts);

    [Test]
    public async Task ShouldShowTheStudentOnlyTheHomeworkOfTheirOwnClass()
    {
        var setUp = await SetUpAsync("Homework Mine", "homework-mine.localhost");
        await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));
        await TestApp.SendAsync<Guid>(Publish(setUp.OtherCourseId, setUp.CampusId, "Other class essay", Published.AddDays(1)));

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        var mine = await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery());

        var item = mine.ShouldHaveSingleItem();
        item.Title.ShouldBe("Fractions worksheet");
        item.CourseId.ShouldBe(setUp.EnrolledCourseId);
        item.CourseName.ShouldBe("Math");
        item.DueAt.ShouldBe(Published.AddDays(3));
    }

    [Test]
    public async Task ShouldRefuseTheHomeworkWhenTheLmsModuleIsOff()
    {
        var setUp = await SetUpAsync("Homework No Module", "homework-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery()));
        refused.ModuleCode.ShouldBe(ModuleCode.Lms);
    }

    private static PublishAssignmentCommand Publish(Guid courseId, Guid campusId, string title, DateTimeOffset dueAt) => new()
    {
        CourseId = courseId,
        CampusId = campusId,
        Title = title,
        Instructions = "Solve the questions.",
        PublishedAt = Published,
        DueAt = dueAt,
        SubmissionMode = AssignmentSubmissionMode.DigitalUpload,
    };

    /// <summary>A school with two classes, each with its course, and Ali enrolled in the first class only.</summary>
    private static async Task<Setup> SetUpAsync(string name, string domain, ModuleCode[]? modules = null)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, modules ?? [ModuleCode.Lms, ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);

        var enrolledOffering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(enrolledOffering);
        var otherOffering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class2, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(otherOffering);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var enrolledCourse = Course.Create(school.Id, enrolledOffering.Id, "Math", teacher.Id, campusId);
        await TestApp.AddAsync(enrolledCourse);
        var otherCourse = Course.Create(school.Id, otherOffering.Id, "English", teacher.Id, campusId);
        await TestApp.AddAsync(otherCourse);

        var submitterId = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);

        var ali = await AdmitAndEnrolAsync("Ali", enrolledOffering.PublicId);
        var accounts = new Dictionary<Guid, string>
        {
            [ali] = await CreateStudentAccountAsync(school.Id, domain, "ali", ali),
        };

        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);
        return new Setup(school, enrolledCourse.PublicId, otherCourse.PublicId, await CampusPublicIdAsync(school.Id), ali, submitterId, accounts);
    }

    private static async Task<Guid> CampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId).Select(c => c.PublicId).FirstAsync();
    }

    /// <summary>Creates a sign-in account for a student and links it to the student's person, as a student would sign in.</summary>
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
