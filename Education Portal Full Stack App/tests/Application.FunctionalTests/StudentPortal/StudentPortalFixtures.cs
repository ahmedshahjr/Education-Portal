using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Homework.Commands.PublishAssignment;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.FunctionalTests.StudentPortal;

/// <summary>Shared test data for the student portal tests (EDP-64): a student's sign-in account, admission and enrolment.</summary>
internal static class StudentPortalFixtures
{
    /// <summary>A digital-upload homework for a course, published at the given time and due at the given time.</summary>
    public static PublishAssignmentCommand PublishDigitalHomework(Guid courseId, Guid campusId, string title, DateTimeOffset publishedAt, DateTimeOffset dueAt) => new()
    {
        CourseId = courseId,
        CampusId = campusId,
        Title = title,
        Instructions = "Solve the questions.",
        PublishedAt = publishedAt,
        DueAt = dueAt,
        SubmissionMode = AssignmentSubmissionMode.DigitalUpload,
    };

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    /// <summary>Creates a sign-in account for a student and links it to the student's person, as a student would sign in.</summary>
    public static async Task<string> CreateStudentAccountAsync(int schoolId, string domain, string login, Guid studentPublicId)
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

    public static async Task<Guid> AdmitAndEnrolAsync(string firstName, Guid classOfferingId)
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

    /// <summary>Moves a homework's due date into the past, as a teacher correcting it would.</summary>
    public static async Task MoveDueDateToYesterdayAsync(Guid assignmentPublicId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var yesterday = DateTimeOffset.UtcNow.AddDays(-1);
        await context.Assignments.Where(a => a.PublicId == assignmentPublicId)
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.DueAt, yesterday));
    }

    public static async Task<Guid> CampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId).Select(c => c.PublicId).FirstAsync();
    }
}
