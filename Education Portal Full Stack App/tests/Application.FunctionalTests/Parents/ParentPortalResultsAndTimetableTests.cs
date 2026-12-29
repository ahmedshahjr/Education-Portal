using System.Text;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Academics.Commands.RecordScore;
using EducationPortal.Application.Exams.Commands.CreateExamPaper;
using EducationPortal.Application.Exams.Commands.ReviewMarkSheet;
using EducationPortal.Application.Exams.Commands.CreateExamTerm;
using EducationPortal.Application.Exams.Commands.PublishExamTerm;
using EducationPortal.Application.Exams.Commands.SubmitMarkSheet;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Application.Exams.Queries.GetMarkSheet;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Parents.Queries.GetMyChildPublishedResults;
using EducationPortal.Application.Parents.Queries.GetMyChildResultPdf;
using EducationPortal.Application.Parents.Queries.GetMyChildTimetable;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Parents;

/// <summary>
/// A parent's view of a linked child's published results (report cards) and timetable (EDP-65). A draft is never shown, a child not
/// linked to the parent is refused, and the timetable holds only the child's own classes.
/// </summary>
public class ParentPortalResultsAndTimetableTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static Weekday TodayWeekday() => (Weekday)((((int)DateTime.UtcNow.DayOfWeek) + 6) % 7 + 1);

    [Test]
    public async Task ShouldShowTheParentTheLinkedChildsPublishedResults()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Results", "parent-results.localhost");
        await PublishMathAsync(setUp, score: 80m);

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var results = await TestApp.SendAsync<IReadOnlyList<MyTermResultDto>>(new GetMyChildPublishedResultsQuery { StudentId = setUp.AliId });

        var term = results.ShouldHaveSingleItem();
        term.Percentage.ShouldBe(80m);
        term.Subjects.ShouldHaveSingleItem().Obtained.ShouldBe(80m);
    }

    [Test]
    public async Task ShouldRenderTheLinkedChildsPublishedTermAsAReportCardPdf()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Result Pdf", "parent-result-pdf.localhost");
        await PublishMathAsync(setUp, score: 80m);

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var term = (await TestApp.SendAsync<IReadOnlyList<MyTermResultDto>>(new GetMyChildPublishedResultsQuery { StudentId = setUp.AliId })).ShouldHaveSingleItem();
        var (content, fileName) = await TestApp.SendAsync<(byte[] Content, string FileName)>(
            new GetMyChildResultPdfQuery { StudentId = setUp.AliId, ExamTermId = term.ExamTermId });

        Encoding.ASCII.GetString(content, 0, 5).ShouldBe("%PDF-");
        fileName.ShouldBe($"report-card-{term.ExamTermName}.pdf");
    }

    [Test]
    public async Task ShouldDrawTheSchoolLogoOnTheReportCardWhenTheSchoolHasOne()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Result Logo", "parent-result-logo.localhost");
        await PublishMathAsync(setUp, score: 80m);
        await TestApp.AddAsync(new BrandingImage(setUp.School.Id, BrandingImageKind.Logo, TestImages.Png));

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var term = (await TestApp.SendAsync<IReadOnlyList<MyTermResultDto>>(new GetMyChildPublishedResultsQuery { StudentId = setUp.AliId })).ShouldHaveSingleItem();
        var (content, _) = await TestApp.SendAsync<(byte[] Content, string FileName)>(
            new GetMyChildResultPdfQuery { StudentId = setUp.AliId, ExamTermId = term.ExamTermId });

        Encoding.ASCII.GetString(content).ShouldContain("/Image");
    }

    [Test]
    public async Task ShouldNotRenderAnUnpublishedTermOrAnUnlinkedChild()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Result Pdf Denied", "parent-result-pdf-denied.localhost");
        var termId = await CreateTermAsync(setUp);

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetMyChildResultPdfQuery { StudentId = setUp.AliId, ExamTermId = termId }));
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetMyChildResultPdfQuery { StudentId = setUp.ZaraId, ExamTermId = termId }));
    }

    [Test]
    public async Task ShouldNotShowTheParentAnUnpublishedTerm()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Draft Results", "parent-draft-results.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId);
        var assessmentId = (await TestApp.SendAsync<MarkSheetDetailDto>(new GetMarkSheetQuery { ExamPaperId = paperId })).AssessmentId;
        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessmentId, StudentId = setUp.AliId, Value = 80m });
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.PrincipalId, [Roles.Administrator]);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        (await TestApp.SendAsync<IReadOnlyList<MyTermResultDto>>(new GetMyChildPublishedResultsQuery { StudentId = setUp.AliId })).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseTheResultsOfAChildNotLinkedToTheParent()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Results Unlinked", "parent-results-unlinked.localhost");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<MyTermResultDto>>(new GetMyChildPublishedResultsQuery { StudentId = setUp.ZaraId }));
    }

    [Test]
    public async Task ShouldShowTheChildsLessonsForTheDayOfTheirOwnClassOnly()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Timetable", "parent-timetable.localhost");
        var (courseId, campusId) = await InternalIdsAsync(setUp);
        await TestApp.AddAsync(TimetableSlot.Create(setUp.School.Id, courseId, campusId, TodayWeekday(), new TimeOnly(9, 0), new TimeOnly(10, 0), "Room 2"));

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var lessons = await TestApp.SendAsync<IReadOnlyList<TimetableSlotDto>>(new GetMyChildTimetableQuery { StudentId = setUp.AliId, Date = Today });

        lessons.ShouldHaveSingleItem().CourseName.ShouldBe("Math");
    }

    [Test]
    public async Task ShouldRefuseTheTimetableOfAChildNotLinkedToTheParent()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Timetable Unlinked", "parent-timetable-unlinked.localhost");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<TimetableSlotDto>>(new GetMyChildTimetableQuery { StudentId = setUp.ZaraId, Date = Today }));
    }

    /// <summary>The internal keys of the Math course and the campus, which the timetable entity takes.</summary>
    private static async Task<(int CourseId, int CampusId)> InternalIdsAsync(ParentSetup setUp)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(setUp.School.Id));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var courseId = await context.Courses.Where(c => c.PublicId == setUp.MathCourseId).Select(c => c.Id).SingleAsync();
        var campusId = await context.Campuses.Where(c => c.PublicId == setUp.CampusId).Select(c => c.Id).SingleAsync();
        return (courseId, campusId);
    }

    private static async Task PublishMathAsync(ParentSetup setUp, decimal score)
    {
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId);
        var assessmentId = (await TestApp.SendAsync<MarkSheetDetailDto>(new GetMarkSheetQuery { ExamPaperId = paperId })).AssessmentId;
        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessmentId, StudentId = setUp.AliId, Value = score });
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.PrincipalId, [Roles.Administrator]);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });
        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });
    }

    private static async Task<Guid> CreateTermAsync(ParentSetup setUp)
    {
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        return await TestApp.SendAsync<Guid>(new CreateExamTermCommand
        {
            CampusId = setUp.CampusId,
            Name = "Mid Term",
            AcademicYear = "2026-27",
            GradingScaleId = setUp.GradingScaleId,
        });
    }

    private static async Task<Guid> CreatePaperAsync(ParentSetup setUp, Guid termId) =>
        await TestApp.SendAsync<Guid>(new CreateExamPaperCommand
        {
            ExamTermId = termId,
            CourseId = setUp.MathCourseId,
            PaperDate = Today,
            MaximumMarks = 100m,
            PassingMarks = 40m,
            Weight = 20m,
        });
}
