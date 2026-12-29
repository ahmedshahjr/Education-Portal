using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Homework.Commands.GradeAssignment;
using EducationPortal.Application.Homework.Commands.ArchiveAssignment;
using EducationPortal.Application.Homework.Commands.CloseAssignment;
using EducationPortal.Application.Homework.Commands.PublishAssignment;
using EducationPortal.Application.Homework.Queries.GetAssignments;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Homework.Queries.GetAssignmentSubmissions;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.StudentPortal.Commands.SubmitMyHomework;
using EducationPortal.Application.StudentPortal.Commands.UploadMyHomeworkFile;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Homework;

/// <summary>
/// The grading screen's roster (EDP-61). Covers the class roster with and without grades, a teacher of another course, a teacher
/// not assigned to the campus, a school without the LMS module and another school's assignment.
/// </summary>
public class GetAssignmentSubmissionsTests : TestBase
{
    private static readonly DateTimeOffset Published = new(DateTime.UtcNow.Date, TimeSpan.Zero);

    [Test]
    public async Task ShouldListEveryStudentOfTheClassWithTheirGrade()
    {
        var setUp = await SetUpAsync("Roster Admin", "roster-admin.localhost");
        await TestApp.SendAsync(new GradeAssignmentCommand { AssignmentId = setUp.AssignmentId, StudentId = setUp.Ali, Score = 7, Feedback = "Good" });

        var rows = await TestApp.SendAsync<IReadOnlyList<AssignmentSubmissionDto>>(new GetAssignmentSubmissionsQuery { AssignmentId = setUp.AssignmentId });

        rows.Count.ShouldBe(2);
        var ali = rows.Single(r => r.StudentId == setUp.Ali);
        ali.Score.ShouldBe(7m);
        ali.Feedback.ShouldBe("Good");
        var sara = rows.Single(r => r.StudentId == setUp.Sara);
        sara.Score.ShouldBeNull();
        sara.Feedback.ShouldBeNull();
    }

    [Test]
    public async Task ShouldFlagWorkHandedInAfterTheDueDateAsLate()
    {
        // A student cannot hand in late, so the work is late only when the due date is moved to before the hand-in.
        var setUp = await SetUpAsync("Roster Late", "roster-late.localhost");
        var aliAccount = await StudentPortalFixtures.CreateStudentAccountAsync(setUp.School.Id, "roster-late.localhost", "ali", setUp.Ali);
        TestApp.RunAsExistingUser(setUp.School.Id, aliAccount, [Roles.Administrator]);
        await TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = setUp.AssignmentId });
        await StudentPortalFixtures.MoveDueDateToYesterdayAsync(setUp.AssignmentId);

        await TestApp.RunAsUserAsync(setUp.School.Id, "late@roster-late.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var rows = await TestApp.SendAsync<IReadOnlyList<AssignmentSubmissionDto>>(new GetAssignmentSubmissionsQuery { AssignmentId = setUp.AssignmentId });

        rows.Single(r => r.StudentId == setUp.Ali).IsLate.ShouldBeTrue();
        rows.Single(r => r.StudentId == setUp.Sara).IsLate.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldShowWhoHandedInAFileAndWhenSoTheTeacherCanDownloadIt()
    {
        var setUp = await SetUpAsync("Roster Files", "roster-files.localhost");
        var aliAccount = await StudentPortalFixtures.CreateStudentAccountAsync(setUp.School.Id, "roster-files.localhost", "ali", setUp.Ali);
        TestApp.RunAsExistingUser(setUp.School.Id, aliAccount, [Roles.Administrator]);
        await TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = setUp.AssignmentId });
        await TestApp.SendAsync(new UploadMyHomeworkFileCommand { AssignmentId = setUp.AssignmentId, FileName = "ali.pdf", Content = [.. "%PDF-1.4\n%ali\n"u8] });

        await TestApp.RunAsUserAsync(setUp.School.Id, "reviewer@roster-files.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var rows = await TestApp.SendAsync<IReadOnlyList<AssignmentSubmissionDto>>(new GetAssignmentSubmissionsQuery { AssignmentId = setUp.AssignmentId });

        var ali = rows.Single(r => r.StudentId == setUp.Ali);
        ali.Files.Count.ShouldBe(1);
        ali.SubmittedAt.ShouldNotBeNull();
        var sara = rows.Single(r => r.StudentId == setUp.Sara);
        sara.Files.ShouldBeEmpty();
        sara.SubmittedAt.ShouldBeNull();
    }

    [Test]
    public async Task ShouldCountHandedInWorkAgainstTheWholeClassInTheList()
    {
        var setUp = await SetUpAsync("Roster Counts", "roster-counts.localhost");
        var aliAccount = await StudentPortalFixtures.CreateStudentAccountAsync(setUp.School.Id, "roster-counts.localhost", "ali", setUp.Ali);
        TestApp.RunAsExistingUser(setUp.School.Id, aliAccount, [Roles.Administrator]);
        await TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = setUp.AssignmentId });

        await TestApp.RunAsUserAsync(setUp.School.Id, "lister@roster-counts.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var list = await TestApp.SendAsync<IReadOnlyList<AssignmentDto>>(new GetAssignmentsQuery { CourseId = setUp.CourseId });

        var homework = list.Single(a => a.Id == setUp.AssignmentId);
        homework.SubmittedCount.ShouldBe(1);
        homework.RosterCount.ShouldBe(2);
    }

    [Test]
    public async Task ShouldRefuseAHandInOnAClosedAssignment()
    {
        var setUp = await SetUpAsync("Close Hand In", "close-hand-in.localhost");
        var aliAccount = await StudentPortalFixtures.CreateStudentAccountAsync(setUp.School.Id, "close-hand-in.localhost", "ali", setUp.Ali);
        await TestApp.RunAsUserAsync(setUp.School.Id, "closer@close-hand-in.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        await TestApp.SendAsync(new CloseAssignmentCommand { AssignmentId = setUp.AssignmentId });
        TestApp.RunAsExistingUser(setUp.School.Id, aliAccount, [Roles.Administrator]);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = setUp.AssignmentId }));
    }

    [Test]
    public async Task ShouldHideAnArchivedAssignmentFromTheListAndKeepIt()
    {
        var setUp = await SetUpAsync("Archive List", "archive-list.localhost");
        await TestApp.SendAsync(new ArchiveAssignmentCommand { AssignmentId = setUp.AssignmentId });

        var list = await TestApp.SendAsync<IReadOnlyList<AssignmentDto>>(new GetAssignmentsQuery { CourseId = setUp.CourseId });

        list.ShouldBeEmpty();
        var rows = await TestApp.SendAsync<IReadOnlyList<AssignmentSubmissionDto>>(new GetAssignmentSubmissionsQuery { AssignmentId = setUp.AssignmentId });
        rows.Count.ShouldBe(2);
    }

    [Test]
    public async Task ShouldRefuseClosingWhenTheLmsModuleIsOff()
    {
        var setUp = await SetUpAsync("Close No Module", "close-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new CloseAssignmentCommand { AssignmentId = setUp.AssignmentId }));
        refused.ModuleCode.ShouldBe(ModuleCode.Lms);
    }

    [Test]
    public async Task ShouldRefuseArchivingAnAssignmentOfAnotherSchool()
    {
        var mine = await SetUpAsync("Archive Mine", "archive-mine.localhost");
        var theirs = await SetUpAsync("Archive Theirs", "archive-theirs.localhost");
        TestApp.UseTenant(mine.School.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new ArchiveAssignmentCommand { AssignmentId = theirs.AssignmentId }));
    }

    [Test]
    public async Task ShouldRefuseAnotherTeachersCourse()
    {
        var setUp = await SetUpAsync("Roster Other", "roster-other.localhost");
        await MakeTeacherAccountAsync(setUp, "other.teacher@roster-other.localhost", campusAssigned: true, teacherIsOwner: false);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<AssignmentSubmissionDto>>(new GetAssignmentSubmissionsQuery { AssignmentId = setUp.AssignmentId }));
    }

    [Test]
    public async Task ShouldRefuseTheCourseTeacherWhoIsNotAssignedToTheCampus()
    {
        var setUp = await SetUpAsync("Roster Campus", "roster-campus.localhost");
        await MakeTeacherAccountAsync(setUp, "unassigned.teacher@roster-campus.localhost", campusAssigned: false, teacherIsOwner: true);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<AssignmentSubmissionDto>>(new GetAssignmentSubmissionsQuery { AssignmentId = setUp.AssignmentId }));
    }

    [Test]
    public async Task ShouldRefuseWhenTheLmsModuleIsOff()
    {
        var setUp = await SetUpAsync("Roster No Module", "roster-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<AssignmentSubmissionDto>>(new GetAssignmentSubmissionsQuery { AssignmentId = setUp.AssignmentId }));
        refused.ModuleCode.ShouldBe(ModuleCode.Lms);
    }

    [Test]
    public async Task ShouldRefuseAnAssignmentOfAnotherSchool()
    {
        var mine = await SetUpAsync("Roster Mine", "roster-mine.localhost");
        var theirs = await SetUpAsync("Roster Theirs", "roster-theirs.localhost");
        TestApp.UseTenant(mine.School.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<AssignmentSubmissionDto>>(new GetAssignmentSubmissionsQuery { AssignmentId = theirs.AssignmentId }));
    }

    private sealed record RosterSetUp(EntityIds School, int CampusId, int OfferingId, int TeacherId, Guid AssignmentId, Guid Ali, Guid Sara, Guid CourseId);

    private static async Task<RosterSetUp> SetUpAsync(string name, string domain, ModuleCode[]? modules = null)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, modules ?? [ModuleCode.Lms, ModuleCode.Students, ModuleCode.AcademicSetup]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var course = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusId);
        await TestApp.AddAsync(course);

        var ali = await TestApp.SendAsync<Guid>(AdmissionFor("Ali", "Khan"));
        var sara = await TestApp.SendAsync<Guid>(AdmissionFor("Sara", "Ahmed"));
        await TestApp.SendAsync(new EnrolStudentCommand { StudentId = ali, ClassOfferingId = offering.PublicId });
        await TestApp.SendAsync(new EnrolStudentCommand { StudentId = sara, ClassOfferingId = offering.PublicId });

        var lmsOn = modules is null || modules.Contains(ModuleCode.Lms);
        var assignmentId = lmsOn
            ? await TestApp.SendAsync<Guid>(new PublishAssignmentCommand
            {
                CourseId = course.PublicId,
                CampusId = await CampusPublicIdAsync(school.Id),
                Title = "Fractions worksheet",
                PublishedAt = Published,
                DueAt = Published.AddDays(2),
                SubmissionMode = AssignmentSubmissionMode.DigitalUpload,
                MaxMarks = 10,
            })
            : Guid.NewGuid();

        return new RosterSetUp(school, campusId, offering.Id, teacher.Id, assignmentId, ali, sara, course.PublicId);
    }

    /// <summary>
    /// Signs in as a teacher who has the LMS View right. The account is the course's teacher, or another teacher of the school, and is
    /// assigned to the campus or not.
    /// </summary>
    private static async Task MakeTeacherAccountAsync(RosterSetUp setUp, string email, bool campusAssigned, bool teacherIsOwner)
    {
        var schoolId = setUp.School.Id;
        var userId = await TestApp.RunAsUserAsync(schoolId, email, TestApp.AdministratorPassword, []);
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var person = teacherIsOwner
            ? await context.UserDetails.SingleAsync(u => u.Id == setUp.TeacherId)
            : UserDetails.Create(schoolId, "Other", null, "Teacher", UserType.Teacher, null);
        if (!teacherIsOwner)
        {
            context.UserDetails.Add(person);
            await context.SaveChangesAsync();
        }

        var role = SchoolRole.Create(schoolId, "Homework teacher");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();
        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Lms);
        var campus = await context.Campuses.SingleAsync(c => c.Id == setUp.CampusId);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, true, true, true, true, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        if (campusAssigned)
        {
            context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, setUp.CampusId));
        }

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
        TestApp.UseTenant(schoolId);
    }

    private static async Task<Guid> CampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId).Select(c => c.PublicId).FirstAsync();
    }

    private static CreateStudentAdmissionCommand AdmissionFor(string firstName, string lastName) => new()
    {
        FirstName = firstName,
        LastName = lastName,
        DateOfBirth = new DateOnly(2015, 4, 1),
        Gender = Gender.Female,
        FatherName = "Test Father",
        Nationality = "Pakistani",
        Address = "1 Test Road",
        City = "Lahore",
        ClassApplied = "Class 1",
        GuardianPhone = "+15555550100",
        AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
    };
}
