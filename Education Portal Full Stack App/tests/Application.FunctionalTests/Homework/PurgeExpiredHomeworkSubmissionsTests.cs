using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Homework.Commands.PurgeExpiredHomeworkSubmissions;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Web.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Homework;

/// <summary>
/// The homework retention purge (EDP-61). The files and comments of a closed academic year are deleted five years after its end
/// date; the final score is kept. Covers the boundary day, a year that is still open, and another school's year, which is never
/// touched by the purge of the first.
/// </summary>
public class PurgeExpiredHomeworkSubmissionsTests : TestBase
{
    private static readonly DateOnly YearEnd = new(2020, 7, 31);
    private static readonly DateTimeOffset Published = new(2020, 6, 1, 9, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task ShouldDeleteTheFilesAndCommentsFiveYearsAfterTheYearClosedAndKeepTheScore()
    {
        var setUp = await SetUpSubmissionAsync("Retention Boundary", "retention-boundary.localhost", closed: true);

        (await PurgeAsync(YearEnd.AddYears(5).AddDays(-1))).ShouldBe(new HomeworkSubmissionPurgeCounts(0, 0));
        (await StateAsync(setUp)).ShouldBe((FilesStored: 1, Feedback: "Well done", Score: 8m));

        (await PurgeAsync(YearEnd.AddYears(5))).ShouldBe(new HomeworkSubmissionPurgeCounts(1, 1));
        (await StateAsync(setUp)).ShouldBe((FilesStored: 0, Feedback: null, Score: 8m));
    }

    [Test]
    public async Task ShouldKeepEverythingOfAYearThatIsStillOpen()
    {
        var setUp = await SetUpSubmissionAsync("Retention Open", "retention-open.localhost", closed: false);

        (await PurgeAsync(YearEnd.AddYears(10))).ShouldBe(new HomeworkSubmissionPurgeCounts(0, 0));
        (await StateAsync(setUp)).ShouldBe((FilesStored: 1, Feedback: "Well done", Score: 8m));
    }

    [Test]
    public async Task ShouldPurgeOnlyTheSchoolWhoseYearClosedAndLeaveAnotherSchoolsWorkAlone()
    {
        var open = await SetUpSubmissionAsync("Retention Other Open", "retention-other-open.localhost", closed: false);
        var closed = await SetUpSubmissionAsync("Retention Other Closed", "retention-other-closed.localhost", closed: true);

        (await PurgeAsync(YearEnd.AddYears(5))).ShouldBe(new HomeworkSubmissionPurgeCounts(1, 1));
        (await StateAsync(open)).ShouldBe((FilesStored: 1, Feedback: "Well done", Score: 8m));
        (await StateAsync(closed)).ShouldBe((FilesStored: 0, Feedback: null, Score: 8m));
    }

    private static Task<HomeworkSubmissionPurgeCounts> PurgeAsync(DateOnly today) =>
        HomeworkSubmissionRetentionJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, today, HomeworkSubmissionRetentionOptions.DefaultRetentionYears, CancellationToken.None);

    /// <summary>One school with a class, a graded submission with a file and a comment. The year is closed or left open.</summary>
    private static async Task<SubmissionSetUp> SetUpSubmissionAsync(string name, string domain, bool closed)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Lms, ModuleCode.Students, ModuleCode.AcademicSetup]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var year = AcademicYear.Create(school.Id, "2019-20", YearEnd.AddYears(-1).AddDays(1), YearEnd);
        if (closed)
        {
            year.SetStatus(AcademicYearStatus.Closed);
        }

        await TestApp.AddAsync(year);

        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2019-20", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var course = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusId);
        await TestApp.AddAsync(course);
        var assignment = Assignment.Create(school.Id, course.Id, campusId, "Worksheet", null, Published, Published.AddDays(7), AssignmentSubmissionMode.DigitalUpload, 10m);
        await TestApp.AddAsync(assignment);
        var student = UserDetails.Create(school.Id, "Ali", null, "Student", UserType.Student, null);
        await TestApp.AddAsync(student);
        var submission = AssignmentSubmission.Create(school.Id, campusId, assignment.Id, student.Id);
        submission.Grade(8m, 10m, "Well done");
        await TestApp.AddAsync(submission);
        await TestApp.AddAsync(AssignmentSubmissionFile.Create(school.Id, campusId, submission.Id, "work.pdf", [0x25, 0x50, 0x44, 0x46, 0x2d]));

        return new SubmissionSetUp(school.Id, submission.PublicId);
    }

    /// <summary>The stored file count, the comment and the score of the submission, read as the master tenant.</summary>
    private static async Task<(int FilesStored, string? Feedback, decimal? Score)> StateAsync(SubmissionSetUp setUp)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var submission = await context.AssignmentSubmissions.SingleAsync(s => s.PublicId == setUp.SubmissionId);
        var files = await context.AssignmentSubmissionFiles.CountAsync(f => f.SubmissionId == submission.Id);
        return (files, submission.Feedback, submission.Score);
    }

    private sealed record SubmissionSetUp(int SchoolId, Guid SubmissionId);
}
