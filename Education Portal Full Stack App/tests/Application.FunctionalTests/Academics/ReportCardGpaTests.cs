using EducationPortal.Application.Academics.Commands.RecordScore;
using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Academics.Queries.GetReportCard;
using EducationPortal.Application.Exams.Commands.CreateExamPaper;
using EducationPortal.Application.Exams.Commands.CreateExamTerm;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Application.Exams.Queries.GetMarkSheet;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Academics;

/// <summary>
/// The report card (ADR-019, EDP-10 item 2): a band's grade points are optional, a band without points shows no points and is left out
/// of the GPA, and the GPA weights each graded course by its assessment weight. An ungraded course has no points.
/// </summary>
public class ReportCardGpaTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private sealed record Setup(Guid ClassOfferingId, Guid GradingScaleId, Guid MathCourseId, Guid EnglishCourseId, Guid CampusId, Guid Ali, string AdminId, int SchoolId);

    [Test]
    public async Task ShouldWeightTheGpaByCourseWeightAndCountOnlyBandsWithPoints()
    {
        var setUp = await SetUpAsync("Report GPA", "report-gpa.localhost", includeFailBandWithoutPoints: false);
        var termId = await CreateTermAsync(setUp);
        var mathAssessment = await CreatePaperAssessmentAsync(setUp, termId, setUp.MathCourseId, weight: 20m);
        var englishAssessment = await CreatePaperAssessmentAsync(setUp, termId, setUp.EnglishCourseId, weight: 60m);
        await RecordAsync(setUp, mathAssessment, 80m);
        await RecordAsync(setUp, englishAssessment, 50m);

        var card = await ReportCardAsync(setUp);

        card.Lines.Single(l => l.CourseName == "Math").Letter.ShouldBe("A");
        card.Lines.Single(l => l.CourseName == "Math").Points.ShouldBe(4m);
        card.Lines.Single(l => l.CourseName == "English").Points.ShouldBe(3m);
        card.Gpa.ShouldBe(3.25m);
    }

    [Test]
    public async Task ShouldShowNoPointsAndNoGpaWhenTheBandHasNoPoints()
    {
        var setUp = await SetUpAsync("Report No Points", "report-no-points.localhost", includeFailBandWithoutPoints: true);
        var termId = await CreateTermAsync(setUp);
        var mathAssessment = await CreatePaperAssessmentAsync(setUp, termId, setUp.MathCourseId, weight: 20m);
        await RecordAsync(setUp, mathAssessment, 30m);

        var card = await ReportCardAsync(setUp);

        var math = card.Lines.Single(l => l.CourseName == "Math");
        math.Letter.ShouldBe("F");
        math.Points.ShouldBeNull();
        card.Gpa.ShouldBeNull();
    }

    private static async Task<ReportCardDto> ReportCardAsync(Setup setUp)
    {
        TestApp.RunAsExistingUser(setUp.SchoolId, setUp.AdminId, [Roles.Administrator]);
        return await TestApp.SendAsync<ReportCardDto>(new GetReportCardQuery
        {
            StudentId = setUp.Ali,
            ClassOfferingId = setUp.ClassOfferingId,
            GradingScaleId = setUp.GradingScaleId,
        });
    }

    private static async Task<Setup> SetUpAsync(string name, string domain, bool includeFailBandWithoutPoints)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Exams, ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var math = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusId);
        var english = Course.Create(school.Id, offering.Id, "English", teacher.Id, campusId);
        await TestApp.AddAsync(math);
        await TestApp.AddAsync(english);

        var failBand = includeFailBandWithoutPoints
            ? new GradeBand(0m, 39.99m, "F", null)
            : new GradeBand(0m, 39.99m, "F", 0m);
        var scale = GradingScale.Create(school.Id, "Standard", [failBand, new GradeBand(40m, 69.99m, "B", 3m), new GradeBand(70m, 100m, "A", 4m)]);
        await TestApp.AddAsync(scale);

        var adminId = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        var ali = await StudentPortalFixtures.AdmitAndEnrolAsync("Ali", offering.PublicId);

        return new Setup(offering.PublicId, scale.PublicId, math.PublicId, english.PublicId, await CampusPublicIdAsync(campusId), ali, adminId, school.Id);
    }

    private static async Task<Guid> CreateTermAsync(Setup setUp)
    {
        TestApp.RunAsExistingUser(setUp.SchoolId, setUp.AdminId, [Roles.Administrator]);
        return await TestApp.SendAsync<Guid>(new CreateExamTermCommand
        {
            CampusId = setUp.CampusId,
            Name = "Final Term",
            AcademicYear = "2026-27",
            GradingScaleId = setUp.GradingScaleId,
        });
    }

    private static async Task<Guid> CreatePaperAssessmentAsync(Setup setUp, Guid termId, Guid courseId, decimal weight)
    {
        var paperId = await TestApp.SendAsync<Guid>(new CreateExamPaperCommand
        {
            ExamTermId = termId,
            CourseId = courseId,
            PaperDate = Today,
            MaximumMarks = 100m,
            PassingMarks = 40m,
            Weight = weight,
        });
        return (await TestApp.SendAsync<MarkSheetDetailDto>(new GetMarkSheetQuery { ExamPaperId = paperId })).AssessmentId;
    }

    private static async Task RecordAsync(Setup setUp, Guid assessmentId, decimal value)
    {
        TestApp.RunAsExistingUser(setUp.SchoolId, setUp.AdminId, [Roles.Administrator]);
        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessmentId, StudentId = setUp.Ali, Value = value });
    }

    private static async Task<Guid> CampusPublicIdAsync(int campusId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<EducationPortal.Infrastructure.Data.ApplicationDbContext>();
        return await context.Campuses.Where(c => c.Id == campusId).Select(c => c.PublicId).SingleAsync();
    }
}
