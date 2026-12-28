using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Homework.Commands.GradeAssignment;
using EducationPortal.Application.Homework.Commands.PublishAssignment;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Homework;

/// <summary>
/// Grading an assignment (EDP-61, slice 2). Covers the valid grade and regrade, a score above the maximum marks, a student outside
/// the class, an unscored assignment, a school without the LMS module and another school's assignment.
/// </summary>
public class GradeAssignmentTests : TestBase
{
    private static readonly DateTimeOffset Published = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task ShouldRecordTheScoreAndReplaceItOnARegrade()
    {
        var setUp = await SetUpAsync("Grade One", "grade-one.localhost");

        await TestApp.SendAsync(Grade(setUp, 7, "Good work"));
        await TestApp.SendAsync(Grade(setUp, 9, null));

        var submission = await ReadSubmissionAsync(setUp);
        submission.Score.ShouldBe(9m);
        submission.Feedback.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseAScoreAboveTheMaximumMarks()
    {
        var setUp = await SetUpAsync("Grade Above", "grade-above.localhost");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Grade(setUp, 11, null)));
    }

    [Test]
    public async Task ShouldRefuseAStudentOutsideTheClass()
    {
        var setUp = await SetUpAsync("Grade Outside", "grade-outside.localhost");
        var stranger = await TestApp.SendAsync<Guid>(AdmissionFor("Outside", "Pupil"));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new GradeAssignmentCommand
        {
            AssignmentId = setUp.AssignmentId,
            StudentId = stranger,
            Score = 5,
        }));
    }

    [Test]
    public async Task ShouldRefuseAnUnscoredAssignment()
    {
        var setUp = await SetUpAsync("Grade Unscored", "grade-unscored.localhost", maxMarks: null);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Grade(setUp, 5, null)));
    }

    [Test]
    public async Task ShouldRefuseWhenTheLmsModuleIsOff()
    {
        var setUp = await SetUpAsync("Grade No Module", "grade-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(Grade(setUp, 5, null)));
        refused.ModuleCode.ShouldBe(ModuleCode.Lms);
    }

    [Test]
    public async Task ShouldRefuseAnAssignmentOfAnotherSchool()
    {
        var mine = await SetUpAsync("Grade Mine", "grade-mine.localhost");
        var theirs = await SetUpAsync("Grade Theirs", "grade-theirs.localhost");
        TestApp.UseTenant(mine.School.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(Grade(theirs, 5, null)));
    }

    private static GradeAssignmentCommand Grade(GradeSetUp setUp, decimal score, string? feedback) => new()
    {
        AssignmentId = setUp.AssignmentId,
        StudentId = setUp.Student,
        Score = score,
        Feedback = feedback,
    };

    private sealed record GradeSetUp(EntityIds School, Guid AssignmentId, Guid Student);

    private static async Task<GradeSetUp> SetUpAsync(string name, string domain, ModuleCode[]? modules = null, decimal? maxMarks = 10)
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

        var student = await TestApp.SendAsync<Guid>(AdmissionFor("Ali", "Khan"));
        await TestApp.SendAsync(new EnrolStudentCommand { StudentId = student, ClassOfferingId = offering.PublicId });

        // Without the LMS module nothing can be published, so the test asks for a grade on an id that is never looked up.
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
                MaxMarks = maxMarks,
            })
            : Guid.NewGuid();

        return new GradeSetUp(school, assignmentId, student);
    }

    private static async Task<AssignmentSubmission> ReadSubmissionAsync(GradeSetUp setUp)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.AssignmentSubmissions.SingleAsync(s => s.SchoolId == setUp.School.Id);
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
