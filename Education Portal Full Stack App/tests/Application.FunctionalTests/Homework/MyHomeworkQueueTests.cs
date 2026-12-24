using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.Users;
using EducationPortal.Application.Homework.Commands.PublishAssignment;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Homework.Queries.GetMyHomeworkQueue;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Homework;

/// <summary>
/// The signed-in teacher's own homework queue (EDP-18, Self-Service). The teacher comes from the signed-in account, so one teacher
/// never sees another teacher's assignments, and ungraded work comes first.
/// </summary>
public class MyHomeworkQueueTests : TestBase
{
    private static string Password => TestApp.AdministratorPassword;

    private static readonly DateTimeOffset Published = DateTimeOffset.UtcNow.AddDays(-3);

    [Test]
    public async Task ShouldListOnlyTheSignedInTeachersAssignmentsWithUngradedWorkFirst()
    {
        var school = await TestApp.AddSchoolAsync("Homework Queue", "homework-queue.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Lms, ModuleCode.Students, ModuleCode.AcademicSetup]);
        await TestApp.RunAsUserAsync(school.Id, "admin@homework-queue.localhost", Password, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var campusPublic = await MainCampusPublicIdAsync(school.Id);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);

        var saraId = await PersonAccountFixtures.AddPersonAsync(school.Id, "Sara", "+923001230200");
        var omarId = await PersonAccountFixtures.AddPersonAsync(school.Id, "Omar", "+923001230201");
        var mathCourse = Course.Create(school.Id, offering.Id, "Math", saraId, campusId);
        var physicsCourse = Course.Create(school.Id, offering.Id, "Physics", omarId, campusId);
        await TestApp.AddAsync(mathCourse);
        await TestApp.AddAsync(physicsCourse);

        var fractions = await TestApp.SendAsync<Guid>(Publish(mathCourse.PublicId, campusPublic, "Fractions worksheet"));
        var physics = await TestApp.SendAsync<Guid>(Publish(physicsCourse.PublicId, campusPublic, "Forces lab"));
        var newer = await TestApp.SendAsync<Guid>(Publish(mathCourse.PublicId, campusPublic, "Ratios quiz"));

        var fractionsId = await IntIdAsync(fractions);
        var handedInAli = await AddStudentAsync(school.Id, "Ali");
        var handedInSara = await AddStudentAsync(school.Id, "Sara Ahmed");
        await AddSubmissionAsync(school.Id, campusId, fractionsId, handedInAli, graded: true);
        await AddSubmissionAsync(school.Id, campusId, fractionsId, handedInSara, graded: false);

        var saraUser = await LinkTeacherAsync(school.Id, "sara@homework-queue.localhost", saraId, campusId);
        await LinkTeacherAsync(school.Id, "omar@homework-queue.localhost", omarId, campusId);

        TestApp.RunAsExistingUser(school.Id, saraUser, []);
        var queue = await TestApp.SendAsync<IReadOnlyList<HomeworkQueueItemDto>>(new GetMyHomeworkQueueQuery());

        queue.Count.ShouldBe(2);
        queue.ShouldNotContain(i => i.Id == physics);
        var first = queue[0];
        first.Id.ShouldBe(fractions);
        first.Submitted.ShouldBe(2);
        first.Ungraded.ShouldBe(1);
        queue[1].Id.ShouldBe(newer);
        queue[1].Submitted.ShouldBe(0);
    }

    [Test]
    public async Task ShouldListNothingForAnAccountWithNoLinkedTeacher()
    {
        var school = await TestApp.AddSchoolAsync("Homework Queue None", "homework-queue-none.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Lms, ModuleCode.Students, ModuleCode.AcademicSetup]);
        await TestApp.RunAsUserAsync(school.Id, "admin@homework-queue-none.localhost", Password, [Roles.Administrator]);

        TestApp.UseTenant(school.Id);
        (await TestApp.SendAsync<IReadOnlyList<HomeworkQueueItemDto>>(new GetMyHomeworkQueueQuery())).ShouldBeEmpty();
    }

    private static PublishAssignmentCommand Publish(Guid courseId, Guid campusId, string title) => new()
    {
        CourseId = courseId,
        CampusId = campusId,
        Title = title,
        PublishedAt = Published,
        DueAt = Published.AddDays(7),
        SubmissionMode = AssignmentSubmissionMode.DigitalUpload,
        MaxMarks = 10,
    };

    /// <summary>Links the teacher's account to their staff record, and gives them the LMS View right on their campus.</summary>
    private static async Task<string> LinkTeacherAsync(int schoolId, string email, int personId, int campusId)
    {
        var userId = await TestApp.RunAsUserAsync(schoolId, email, Password, []);
        await PersonAccountFixtures.LinkAccountAsync(email, personId);

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var role = SchoolRole.Create(schoolId, $"Homework teacher {personId}");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();
        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Lms);
        var campus = await context.Campuses.SingleAsync(c => c.Id == campusId);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, true, true, true, true, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        context.UserCampuses.Add(UserCampus.Create(schoolId, personId, campusId));
        await context.SaveChangesAsync();
        return userId;
    }

    private static async Task<int> AddStudentAsync(int schoolId, string firstName)
    {
        var student = UserDetails.Create(schoolId, firstName, null, "Student", UserType.Student, null);
        await TestApp.AddAsync(student);
        return student.Id;
    }

    private static async Task AddSubmissionAsync(int schoolId, int campusId, int assignmentId, int studentId, bool graded)
    {
        var submission = AssignmentSubmission.Create(schoolId, campusId, assignmentId, studentId);
        submission.MarkSubmitted(DateTimeOffset.UtcNow);
        if (graded)
        {
            submission.Grade(8, 10, null);
        }

        await TestApp.AddAsync(submission);
    }

    private static async Task<int> IntIdAsync(Guid assignmentPublicId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Assignments.Where(a => a.PublicId == assignmentPublicId).Select(a => a.Id).SingleAsync();
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
