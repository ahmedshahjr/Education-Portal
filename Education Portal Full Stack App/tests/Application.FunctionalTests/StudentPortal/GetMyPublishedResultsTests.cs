using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Academics.Commands.RecordScore;
using EducationPortal.Application.Exams.Commands.CreateExamPaper;
using EducationPortal.Application.Exams.Commands.CreateExamTerm;
using EducationPortal.Application.Exams.Commands.PublishExamTerm;
using EducationPortal.Application.Exams.Commands.ReviewMarkSheet;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Application.Exams.Queries.GetMarkSheet;
using EducationPortal.Application.Exams.Commands.SubmitMarkSheet;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResultPdf;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;
using System.Text;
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
/// A student's own published results (EDP-64). A student sees only their own approved marks in published terms. Drafts and unpublished
/// terms are not shown, another student's marks are never shown, and an account that is not a student's sees nothing.
/// </summary>
public class GetMyPublishedResultsTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private sealed record Setup(EntityIds School, Guid CampusPublicId, Guid CourseId, Guid GradingScaleId, Guid Ali, Guid Sara, string SubmitterId, string PrincipalId, IReadOnlyDictionary<Guid, string> StudentAccounts);

    [Test]
    public async Task ShouldShowAStudentOnlyTheirOwnApprovedMarksInAPublishedTerm()
    {
        var setUp = await SetUpAsync("Student Results", "student-results.localhost");
        await PublishTermAsync(setUp, aliScore: 80m, saraScore: 35m);

        AsStudent(setUp, setUp.Ali);
        var mine = await TestApp.SendAsync<IReadOnlyList<MyTermResultDto>>(new GetMyPublishedResultsQuery());

        var term = mine.ShouldHaveSingleItem();
        term.Percentage.ShouldBe(80m);
        term.Subjects.ShouldHaveSingleItem().Obtained.ShouldBe(80m);
        term.Subjects.Single().Passed.ShouldBeTrue();

        AsStudent(setUp, setUp.Sara);
        var saras = await TestApp.SendAsync<IReadOnlyList<MyTermResultDto>>(new GetMyPublishedResultsQuery());
        saras.ShouldHaveSingleItem().Subjects.Single().Obtained.ShouldBe(35m);
    }

    [Test]
    public async Task ShouldFilterMyResultsBySubjectAndExamTermAndShowWhenTheTermWasPublished()
    {
        var setUp = await SetUpAsync("Results Filter", "results-filter.localhost");
        await PublishTermAsync(setUp, aliScore: 80m, saraScore: 35m);
        AsStudent(setUp, setUp.Ali);

        var term = (await TestApp.SendAsync<IReadOnlyList<MyTermResultDto>>(new GetMyPublishedResultsQuery())).ShouldHaveSingleItem();
        term.PublishedAt.ShouldNotBeNull();
        var subject = term.Subjects.Single().Subject;

        (await TestApp.SendAsync<IReadOnlyList<MyTermResultDto>>(new GetMyPublishedResultsQuery { Subject = subject })).ShouldHaveSingleItem();
        (await TestApp.SendAsync<IReadOnlyList<MyTermResultDto>>(new GetMyPublishedResultsQuery { Subject = "Not a subject" })).ShouldBeEmpty();
        (await TestApp.SendAsync<IReadOnlyList<MyTermResultDto>>(new GetMyPublishedResultsQuery { ExamTermId = term.ExamTermId })).ShouldHaveSingleItem();
        (await TestApp.SendAsync<IReadOnlyList<MyTermResultDto>>(new GetMyPublishedResultsQuery { ExamTermId = Guid.NewGuid() })).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseASubjectFilterThatIsTooLong()
    {
        var setUp = await SetUpAsync("Results Long", "results-long.localhost");
        AsStudent(setUp, setUp.Ali);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<IReadOnlyList<MyTermResultDto>>(
            new GetMyPublishedResultsQuery { Subject = new string('x', GetMyPublishedResultsQuery.SubjectMaxLength + 1) }));
    }

    [Test]
    public async Task ShouldRefuseAScoreAboveTheAssessmentMaximumAsAValidationError()
    {
        var setUp = await SetUpAsync("Score Above Max", "score-above-max.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId);
        var assessmentId = (await TestApp.SendAsync<MarkSheetDetailDto>(new GetMarkSheetQuery { ExamPaperId = paperId })).AssessmentId;

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(
            new RecordScoreCommand { AssessmentId = assessmentId, StudentId = setUp.Ali, Value = 100000m }));
    }

    [Test]
    public async Task ShouldNotShowTheResultsOfATermThatIsNotPublished()
    {
        var setUp = await SetUpAsync("Student Draft", "student-draft.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId);
        var assessmentId = (await TestApp.SendAsync<MarkSheetDetailDto>(new GetMarkSheetQuery { ExamPaperId = paperId })).AssessmentId;
        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessmentId, StudentId = setUp.Ali, Value = 80m });
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });

        AsStudent(setUp, setUp.Ali);
        (await TestApp.SendAsync<IReadOnlyList<MyTermResultDto>>(new GetMyPublishedResultsQuery())).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldReturnNothingForAnAccountThatIsNotAStudent()
    {
        var setUp = await SetUpAsync("Student Not Student", "student-not-student.localhost");
        AsPrincipal(setUp);

        (await TestApp.SendAsync<IReadOnlyList<MyTermResultDto>>(new GetMyPublishedResultsQuery())).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldDrawTheStudentsOwnPublishedTermAsAReportCardPdf()
    {
        var setUp = await SetUpAsync("Student Report Card", "student-report-card.localhost");
        var termId = await PublishTermAsync(setUp, aliScore: 80m);

        AsStudent(setUp, setUp.Ali);
        var (content, fileName) = await TestApp.SendAsync<(byte[] Content, string FileName)>(new GetMyPublishedResultPdfQuery { ExamTermId = termId });

        Encoding.ASCII.GetString(content, 0, 5).ShouldBe("%PDF-");
        fileName.ShouldStartWith("report-card-");
        fileName.ShouldEndWith(".pdf");
    }

    [Test]
    public async Task ShouldNotDrawADraftTermOrAnAccountThatIsNotAStudent()
    {
        var setUp = await SetUpAsync("Student Report Card Draft", "student-report-card-draft.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId);
        var assessmentId = (await TestApp.SendAsync<MarkSheetDetailDto>(new GetMarkSheetQuery { ExamPaperId = paperId })).AssessmentId;
        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessmentId, StudentId = setUp.Ali, Value = 80m });

        AsStudent(setUp, setUp.Ali);
        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetMyPublishedResultPdfQuery { ExamTermId = termId }));

        AsPrincipal(setUp);
        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetMyPublishedResultPdfQuery { ExamTermId = termId }));
    }

    /// <summary>Creates a term with one paper, records the scores, submits, approves and publishes it. Returns the term's id.</summary>
    private static async Task<Guid> PublishTermAsync(Setup setUp, decimal aliScore, decimal? saraScore = null)
    {
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId);
        var assessmentId = (await TestApp.SendAsync<MarkSheetDetailDto>(new GetMarkSheetQuery { ExamPaperId = paperId })).AssessmentId;
        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessmentId, StudentId = setUp.Ali, Value = aliScore });
        if (saraScore is { } sara)
        {
            await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessmentId, StudentId = setUp.Sara, Value = sara });
        }

        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });
        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });
        return termId;
    }

    private static void AsPrincipal(Setup setUp) => TestApp.RunAsExistingUser(setUp.School.Id, setUp.PrincipalId, [Roles.Administrator]);

    private static void AsStudent(Setup setUp, Guid studentPublicId)
    {
        var accountId = setUp.StudentAccounts[studentPublicId];
        TestApp.RunAsExistingUser(setUp.School.Id, accountId, [Roles.Administrator]);
    }

    private static async Task<Guid> CreateTermAsync(Setup setUp)
    {
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        return await TestApp.SendAsync<Guid>(new CreateExamTermCommand
        {
            CampusId = setUp.CampusPublicId,
            Name = "Mid Term",
            AcademicYear = "2026-27",
            GradingScaleId = setUp.GradingScaleId,
        });
    }

    private static async Task<Guid> CreatePaperAsync(Setup setUp, Guid termId) =>
        await TestApp.SendAsync<Guid>(new CreateExamPaperCommand
        {
            ExamTermId = termId,
            CourseId = setUp.CourseId,
            PaperDate = Today,
            MaximumMarks = 100m,
            PassingMarks = 40m,
            Weight = 20m,
        });

    private static async Task<Setup> SetUpAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Exams, ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var course = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusId);
        await TestApp.AddAsync(course);
        var scale = GradingScale.Create(school.Id, "Standard", [new GradeBand(0m, 39.99m, "F", 0m), new GradeBand(40m, 100m, "A", 4m)]);
        await TestApp.AddAsync(scale);

        var submitterId = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        var principalId = await TestApp.RunAsUserAsync(school.Id, $"principal@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);

        var ali = await StudentPortalFixtures.AdmitAndEnrolAsync("Ali", offering.PublicId);
        var sara = await StudentPortalFixtures.AdmitAndEnrolAsync("Sara", offering.PublicId);
        var accounts = new Dictionary<Guid, string>
        {
            [ali] = await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, domain, "ali", ali),
            [sara] = await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, domain, "sara", sara),
        };

        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);
        return new Setup(school, await CampusPublicIdAsync(campusId), course.PublicId, scale.PublicId, ali, sara, submitterId, principalId, accounts);
    }

    private static async Task<Guid> CampusPublicIdAsync(int campusId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.Id == campusId).Select(c => c.PublicId).SingleAsync();
    }
}
