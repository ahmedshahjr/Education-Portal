using EducationPortal.Application.Exams.Queries.GetMarkSheetHistory;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Application.Parents.Commands.SetGuardianAuthority;
using EducationPortal.Application.Parents.Commands.LinkStudent;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Academics.Commands.RecordScore;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.Exams.Commands.CreateExamPaper;
using EducationPortal.Application.Exams.Commands.CreateExamTerm;
using EducationPortal.Application.Exams.Commands.PublishExamTerm;
using EducationPortal.Application.Exams.Commands.ReopenMarkSheet;
using EducationPortal.Application.Exams.Commands.ReviewMarkSheet;
using EducationPortal.Application.Exams.Commands.SubmitMarkSheet;
using EducationPortal.Application.Exams.Commands.UnpublishExamTerm;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Application.Exams.Queries.GetExamResults;
using EducationPortal.Application.Exams.Queries.GetExamTermBroadsheet;
using EducationPortal.Application.Exams.Queries.GetExamTermReportCards;
using EducationPortal.Application.Exams.Queries.GetExamTermResultPdf;
using EducationPortal.Application.Exams.Queries.GetExamTerms;
using EducationPortal.Application.Exams.Queries.GetMarkSheet;
using EducationPortal.Application.Exams.Queries.GetMarkSheetList;
using EducationPortal.Application.Exams.Queries.GetMarkSheets;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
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
using System.IO.Compression;
using System.Text;

namespace EducationPortal.Application.FunctionalTests.Exams;

/// <summary>
/// Exam terms, subject papers and the mark sheet approval workflow (EDP-36). A teacher enters marks on a draft, submits it, and the
/// principal approves it or returns it with remarks. The submitter cannot review their own sheet, a return needs remarks, marks are
/// locked while a sheet is submitted or approved, and a school without the Exams module is refused.
/// </summary>
public class MarkSheetApprovalTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private sealed record Setup(
        EntityIds School,
        Guid CampusPublicId,
        Guid CourseId,
        Guid GradingScaleId,
        Guid Ali,
        Guid Sara,
        Guid Zain,
        string Domain,
        string SubmitterId,
        string PrincipalId);

    [Test]
    public async Task ShouldCreateAPaperWithADraftSheetAndShowItInTheTermList()
    {
        var setUp = await SetUpAsync("Exam Draft", "exam-draft.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);

        var terms = await TestApp.SendAsync<IReadOnlyList<ExamTermDto>>(new GetExamTermsQuery());
        terms.ShouldHaveSingleItem().PaperCount.ShouldBe(1);

        var sheets = await TestApp.SendAsync<IReadOnlyList<MarkSheetSummaryDto>>(new GetMarkSheetsQuery { ExamTermId = termId });
        sheets.ShouldHaveSingleItem().Status.ShouldBe(MarkSheetStatus.Draft);

        var detail = await TestApp.SendAsync<MarkSheetDetailDto>(new GetMarkSheetQuery { ExamPaperId = paperId });
        detail.Editable.ShouldBeTrue();
        detail.CourseName.ShouldBe("Math");
        detail.MaximumMarks.ShouldBe(100m);
        detail.Rows.Count.ShouldBe(3);
        detail.Rows.All(r => r.ObtainedMarks == null).ShouldBeTrue();
    }

    [Test]
    public async Task ShouldRunSubmitReturnResubmitApproveAndLockTheMarks()
    {
        var setUp = await SetUpAsync("Exam Flow", "exam-flow.localhost");
        var paperId = await CreatePaperAsync(setUp, await CreateTermAsync(setUp), 100m, 40m, 20m);
        var assessmentId = (await TestApp.SendAsync<MarkSheetDetailDto>(new GetMarkSheetQuery { ExamPaperId = paperId })).AssessmentId;
        await RecordAsync(assessmentId, setUp.Ali, 80m);
        await RecordAsync(assessmentId, setUp.Sara, 30m);

        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        (await DetailAsync(paperId)).Status.ShouldBe(MarkSheetStatus.Submitted);
        await Should.ThrowAsync<ValidationException>(() => RecordAsync(assessmentId, setUp.Zain, 50m));

        AsPrincipal(setUp);
        await TestApp.SendAsync(new ReturnMarkSheetCommand { ExamPaperId = paperId, Remarks = "Re-check Sara's paper" });
        var returned = await DetailAsync(paperId);
        returned.Status.ShouldBe(MarkSheetStatus.ReturnedForCorrection);
        returned.ReturnRemarks.ShouldBe("Re-check Sara's paper");
        returned.Editable.ShouldBeTrue();

        await RecordAsync(assessmentId, setUp.Sara, 35m);
        AsSubmitter(setUp);
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });

        var approved = await DetailAsync(paperId);
        approved.Status.ShouldBe(MarkSheetStatus.Approved);
        approved.Editable.ShouldBeFalse();
        approved.ClassAverage.ShouldBe(57.5m);
        approved.PassPercentage.ShouldBe(50m);
        await Should.ThrowAsync<ValidationException>(() => RecordAsync(assessmentId, setUp.Zain, 50m));

        var terms = await TestApp.SendAsync<IReadOnlyList<ExamTermDto>>(new GetExamTermsQuery());
        terms.ShouldHaveSingleItem().ApprovedCount.ShouldBe(1);
    }

    [Test]
    public async Task ShouldRefuseAReviewOfTheSheetTheSameAccountSubmitted()
    {
        var setUp = await SetUpAsync("Exam Self", "exam-self.localhost");
        var paperId = await CreatePaperAsync(setUp, await CreateTermAsync(setUp), 100m, 40m, 20m);

        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ReturnMarkSheetCommand { ExamPaperId = paperId, Remarks = "Fix it" }));
        (await DetailAsync(paperId)).Status.ShouldBe(MarkSheetStatus.Submitted);
    }

    [Test]
    public async Task ShouldRefuseAReturnWithoutRemarksAndAnApprovalOfADraft()
    {
        var setUp = await SetUpAsync("Exam Remarks", "exam-remarks.localhost");
        var paperId = await CreatePaperAsync(setUp, await CreateTermAsync(setUp), 100m, 40m, 20m);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId }));

        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ReturnMarkSheetCommand { ExamPaperId = paperId, Remarks = "   " }));
    }

    [Test]
    public async Task ShouldRefuseAPaperWhosePassingMarksAreAboveTheMaximumAndADuplicatePaper()
    {
        var setUp = await SetUpAsync("Exam Paper Rules", "exam-paper-rules.localhost");
        var termId = await CreateTermAsync(setUp);

        await Should.ThrowAsync<ValidationException>(() => CreatePaperAsync(setUp, termId, 50m, 60m, 10m));
        await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        await Should.ThrowAsync<ValidationException>(() => CreatePaperAsync(setUp, termId, 100m, 40m, 10m));
    }

    [Test]
    public async Task ShouldRefuseWhenTheExamsModuleIsOff()
    {
        var setUp = await SetUpAsync("Exam No Module", "exam-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new CreateExamTermCommand
        {
            CampusId = setUp.CampusPublicId,
            Name = "Mid Term",
            AcademicYear = "2026-27",
            GradingScaleId = setUp.GradingScaleId,
        }));
        refused.ModuleCode.ShouldBe(ModuleCode.Exams);
    }

    [Test]
    public async Task ShouldNotShowAPaperOfAnotherSchool()
    {
        var mine = await SetUpAsync("Exam Mine", "exam-mine.localhost");
        var theirs = await SetUpAsync("Exam Theirs", "exam-theirs.localhost");
        var theirPaper = await CreatePaperAsync(theirs, await CreateTermAsync(theirs), 100m, 40m, 20m);

        AsSubmitter(mine);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<MarkSheetDetailDto>(new GetMarkSheetQuery { ExamPaperId = theirPaper }));
    }

    [Test]
    public async Task ShouldCountAnAbsentPaperAsZeroAndLeaveAnExemptPaperOutOfTheTotals()
    {
        var setUp = await SetUpAsync("Exam Absent Exempt", "exam-absent-exempt.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        var assessmentId = (await DetailAsync(paperId)).AssessmentId;

        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessmentId, StudentId = setUp.Ali, Value = 999m, Absent = true });
        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessmentId, StudentId = setUp.Sara, Value = 0m, Exempt = true });
        await RecordAsync(assessmentId, setUp.Zain, 50m);
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });
        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });

        var results = await TestApp.SendAsync<IReadOnlyList<ExamResultRowDto>>(new GetExamResultsQuery { ExamTermId = termId });
        var ali = results.Single(r => r.StudentName == "Ali Khan").Subjects.ShouldHaveSingleItem();
        ali.IsAbsent.ShouldBeTrue();
        ali.IsPending.ShouldBeFalse();
        ali.Obtained.ShouldBe(0m);
        ali.Passed.ShouldBeFalse();
        results.Single(r => r.StudentName == "Ali Khan").Percentage.ShouldBe(0m);

        var sara = results.Single(r => r.StudentName == "Sara Khan");
        sara.Subjects.ShouldHaveSingleItem().IsExempt.ShouldBeTrue();
        sara.Maximum.ShouldBe(0m);
        sara.Total.ShouldBe(0m);

        var zain = results.Single(r => r.StudentName == "Zain Khan");
        zain.Percentage.ShouldBe(50m);
        zain.Subjects.ShouldHaveSingleItem().IsAbsent.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldKeepTheFinalResultPendingWhileAPaperHasNoScore()
    {
        var setUp = await SetUpAsync("Exam Pending", "exam-pending.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        var assessmentId = (await DetailAsync(paperId)).AssessmentId;

        await RecordAsync(assessmentId, setUp.Ali, 80m);
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });
        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });

        var results = await TestApp.SendAsync<IReadOnlyList<ExamResultRowDto>>(new GetExamResultsQuery { ExamTermId = termId });
        var sara = results.Single(r => r.StudentName == "Sara Khan");
        sara.Subjects.ShouldHaveSingleItem().IsPending.ShouldBeTrue();
        sara.Percentage.ShouldBeNull();
        results.Single(r => r.StudentName == "Ali Khan").Percentage.ShouldBe(80m);
    }

    [Test]
    public async Task ShouldRefuseAStudentWhoIsBothAbsentAndExempt()
    {
        var setUp = await SetUpAsync("Exam Both", "exam-both.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        var assessmentId = (await DetailAsync(paperId)).AssessmentId;

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new RecordScoreCommand
        {
            AssessmentId = assessmentId,
            StudentId = setUp.Ali,
            Value = 0m,
            Absent = true,
            Exempt = true,
        }));
    }

    [Test]
    public async Task ShouldShowTheGradeAndLeaveAnExemptStudentOutOfTheAverage()
    {
        var setUp = await SetUpAsync("Exam Grade Row", "exam-grade-row.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        var assessmentId = (await DetailAsync(paperId)).AssessmentId;

        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessmentId, StudentId = setUp.Ali, Value = 0m, Absent = true });
        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessmentId, StudentId = setUp.Sara, Value = 0m, Exempt = true });
        await RecordAsync(assessmentId, setUp.Zain, 50m);

        var sheet = await DetailAsync(paperId);

        var ali = sheet.Rows.Single(r => r.StudentId == setUp.Ali);
        ali.IsAbsent.ShouldBeTrue();
        ali.Grade.ShouldBe("F");
        var sara = sheet.Rows.Single(r => r.StudentId == setUp.Sara);
        sara.IsExempt.ShouldBeTrue();
        sara.ObtainedMarks.ShouldBeNull();
        sara.Grade.ShouldBeNull();
        var zain = sheet.Rows.Single(r => r.StudentId == setUp.Zain);
        zain.Grade.ShouldBe("A");
        // Average of Ali (absent, zero) and Zain (50); Sara is exempt and left out.
        sheet.ClassAverage.ShouldBe(25m);
    }

    [Test]
    public async Task ShouldKeepAStudentsRemarksWithTheirScoreAndRefuseTooLongOnes()
    {
        var setUp = await SetUpAsync("Exam Remarks", "exam-remarks.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        var assessmentId = (await DetailAsync(paperId)).AssessmentId;

        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessmentId, StudentId = setUp.Ali, Value = 70m, Remarks = "  Good effort  " });
        var sheet = await DetailAsync(paperId);
        sheet.Rows.Single(r => r.StudentId == setUp.Ali).Remarks.ShouldBe("Good effort");

        // A save without remarks keeps them; a blank remark clears them.
        await RecordAsync(assessmentId, setUp.Ali, 75m);
        (await DetailAsync(paperId)).Rows.Single(r => r.StudentId == setUp.Ali).Remarks.ShouldBe("Good effort");
        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessmentId, StudentId = setUp.Ali, Value = 75m, Remarks = " " });
        (await DetailAsync(paperId)).Rows.Single(r => r.StudentId == setUp.Ali).Remarks.ShouldBeNull();

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new RecordScoreCommand
        {
            AssessmentId = assessmentId,
            StudentId = setUp.Sara,
            Value = 10m,
            Remarks = new string('x', 501),
        }));
    }

    [Test]
    public async Task ShouldShowTheStudentsAttendanceOverTheAcademicYearOfTheTerm()
    {
        var setUp = await SetUpAsync("Exam Attendance", "exam-attendance.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        var assessmentId = (await DetailAsync(paperId)).AssessmentId;

        // The academic year named like the term, and two registers of the course's section, one with Ali present and one absent.
        var (schoolId, campusId, classOfferingId, sectionId, aliId) = await SeedAttendanceAsync(setUp);
        await TestApp.AddAsync(AcademicYear.Create(schoolId, "2026-27", Today.AddDays(-30), Today.AddDays(30)));
        var first = AttendanceRegister.Create(schoolId, campusId, sectionId, Today.AddDays(-2), null);
        var second = AttendanceRegister.Create(schoolId, campusId, sectionId, Today.AddDays(-1), null);
        await TestApp.AddAsync(first);
        await TestApp.AddAsync(second);
        await TestApp.AddAsync(AttendanceMark.Create(schoolId, first.Id, aliId, AttendanceStatus.Present, null));
        await TestApp.AddAsync(AttendanceMark.Create(schoolId, second.Id, aliId, AttendanceStatus.Absent, null));

        await RecordAsync(assessmentId, setUp.Ali, 80m);
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });
        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });

        var results = await TestApp.SendAsync<IReadOnlyList<ExamResultRowDto>>(new GetExamResultsQuery { ExamTermId = termId });
        results.Single(r => r.StudentName == "Ali Khan").AttendancePercentage.ShouldBe(50m);
        results.Single(r => r.StudentName == "Zain Khan").AttendancePercentage.ShouldBeNull();
    }

    private static async Task<(int SchoolId, int CampusId, int ClassOfferingId, int SectionId, int AliId)> SeedAttendanceAsync(Setup setUp)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(setUp.School.Id, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var course = await context.Courses.AsNoTracking().SingleAsync(c => c.PublicId == setUp.CourseId);
        var aliId = await context.UserDetails.AsNoTracking().Where(u => u.PublicId == setUp.Ali).Select(u => u.Id).SingleAsync();
        var section = Section.Create(setUp.School.Id, course.CampusId, course.ClassOfferingId, "A");
        await TestApp.AddAsync(section);
        return (setUp.School.Id, course.CampusId, course.ClassOfferingId, section.Id, aliId);
    }

    [Test]
    public async Task ShouldListOnlyTheTermsOfTheChosenCampusAndRefuseAnUnknownOne()
    {
        var setUp = await SetUpAsync("Exam Campus Filter", "exam-campus-filter.localhost");
        var termId = await CreateTermAsync(setUp);

        var terms = await TestApp.SendAsync<IReadOnlyList<ExamTermDto>>(new GetExamTermsQuery { CampusId = setUp.CampusPublicId });
        terms.Single().Id.ShouldBe(termId);
        terms.Single().CampusName.ShouldNotBeNullOrWhiteSpace();

        await Should.ThrowAsync<Ardalis.GuardClauses.NotFoundException>(() =>
            TestApp.SendAsync<IReadOnlyList<ExamTermDto>>(new GetExamTermsQuery { CampusId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldReopenAnApprovedSheetWithAReasonAndKeepTheReasonInTheAuditLog()
    {
        var setUp = await SetUpAsync("Exam Reopen", "exam-reopen.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await ApprovedPaperAsync(setUp, termId);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ReopenMarkSheetCommand { ExamPaperId = paperId, Reason = " " }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ReopenMarkSheetCommand { ExamPaperId = paperId, Reason = new string('x', 501) }));
        AsSubmitter(setUp);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ReopenMarkSheetCommand { ExamPaperId = paperId, Reason = "Wrong total" }));

        AsPrincipal(setUp);
        await TestApp.SendAsync(new ReopenMarkSheetCommand { ExamPaperId = paperId, Reason = "Wrong total" });

        var sheet = await DetailAsync(paperId);
        sheet.Status.ShouldBe(MarkSheetStatus.ReturnedForCorrection);
        sheet.Editable.ShouldBeTrue();
        sheet.ReturnRemarks.ShouldBe("Wrong total");
        // The audit log is append only, so records of other tests are still there: pick this reopening by its reason.
        (await AuditDetailsAsync(SecurityAuditEventType.MarkSheetReopened)).Where(d => d!.Contains("Wrong total")).ShouldHaveSingleItem();
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ReopenMarkSheetCommand { ExamPaperId = paperId, Reason = "Again" }));
    }

    [Test]
    public async Task ShouldKeepEveryStepOfAMarkSheetInItsHistory()
    {
        var setUp = await SetUpAsync("Exam History", "exam-history.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        (await HistoryAsync(paperId)).ShouldBeEmpty();
        await RecordAsync((await DetailAsync(paperId)).AssessmentId, setUp.Ali, 80m);

        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ReturnMarkSheetCommand { ExamPaperId = paperId, Remarks = "Check the total" });
        AsSubmitter(setUp);
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });
        await TestApp.SendAsync(new ReopenMarkSheetCommand { ExamPaperId = paperId, Reason = "Wrong mark" });

        var history = await HistoryAsync(paperId);

        history.Select(e => e.Action).ShouldBe(
            [MarkSheetAction.Submitted, MarkSheetAction.Returned, MarkSheetAction.Submitted, MarkSheetAction.Approved, MarkSheetAction.Reopened]);
        history.Select(e => e.Remarks).ShouldBe([null, "Check the total", null, null, "Wrong mark"]);
    }

    [Test]
    public async Task ShouldNotShowTheHistoryOfAnotherSchoolOrAnotherCampus()
    {
        var mine = await SetUpAsync("Exam History Mine", "exam-history-mine.localhost");
        var theirs = await SetUpAsync("Exam History Theirs", "exam-history-theirs.localhost");
        var theirPaper = await CreatePaperAsync(theirs, await CreateTermAsync(theirs), 100m, 40m, 20m);

        AsSubmitter(mine);
        await Should.ThrowAsync<NotFoundException>(() => HistoryAsync(theirPaper));

        AsSubmitter(theirs);
        await SignInWithExamsRightAsync(theirs, canExport: false, assignCampus: false);
        await Should.ThrowAsync<ForbiddenAccessException>(() => HistoryAsync(theirPaper));
    }

    private static Task<IReadOnlyList<MarkSheetEventDto>> HistoryAsync(Guid paperId) =>
        TestApp.SendAsync<IReadOnlyList<MarkSheetEventDto>>(new GetMarkSheetHistoryQuery { ExamPaperId = paperId });

    [Test]
    public async Task ShouldTakePublishedResultsBackSoThatAMarkCanBeCorrectedAndPublishedAgain()
    {
        var setUp = await SetUpAsync("Exam Unpublish", "exam-unpublish.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await ApprovedPaperAsync(setUp, termId);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new UnpublishExamTermCommand { ExamTermId = termId, Reason = "Not published yet" }));
        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });

        // While the results are out, nothing about the term changes.
        (await DetailAsync(paperId)).TermPublished.ShouldBeTrue();
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ReopenMarkSheetCommand { ExamPaperId = paperId, Reason = "Wrong total" }));
        await Should.ThrowAsync<ValidationException>(() => CreatePaperAsync(setUp, termId, 100m, 40m, 10m));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new UnpublishExamTermCommand { ExamTermId = termId, Reason = "" }));

        await TestApp.SendAsync(new UnpublishExamTermCommand { ExamTermId = termId, Reason = "A mark is wrong" });

        (await TestApp.SendAsync<IReadOnlyList<ExamTermDto>>(new GetExamTermsQuery())).ShouldHaveSingleItem().IsPublished.ShouldBeFalse();
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<IReadOnlyList<ExamResultRowDto>>(new GetExamResultsQuery { ExamTermId = termId }));
        (await AuditDetailsAsync(SecurityAuditEventType.ExamTermUnpublished)).ShouldHaveSingleItem()!.ShouldContain("A mark is wrong");

        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });
        (await TestApp.SendAsync<IReadOnlyList<ExamResultRowDto>>(new GetExamResultsQuery { ExamTermId = termId })).Count.ShouldBe(3);
    }

    [Test]
    public async Task ShouldRefuseCorrectionsAndNewPapersInAClosedPeriod()
    {
        var setUp = await SetUpAsync("Exam Closed Period", "exam-closed-period.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await ApprovedPaperAsync(setUp, termId);
        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });
        await CloseAsync(setUp, DataLockSection.ExamsPublishing);
        await CloseAsync(setUp, DataLockSection.ExamsMarkSheets);

        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(new UnpublishExamTermCommand { ExamTermId = termId, Reason = "A mark is wrong" }));
        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(new ReopenMarkSheetCommand { ExamPaperId = paperId, Reason = "A mark is wrong" }));
        await Should.ThrowAsync<DataLockViolationException>(() => CreatePaperAsync(setUp, termId, 100m, 40m, 10m));
    }

    [Test]
    public async Task ShouldRefuseCorrectionsWithoutTheApproveRightAndForAnotherSchool()
    {
        var setUp = await SetUpAsync("Exam Correct Rights", "exam-correct-rights.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await ApprovedPaperAsync(setUp, termId);
        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });

        await SignInWithExamsRightAsync(setUp, canExport: true, assignCampus: true);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new UnpublishExamTermCommand { ExamTermId = termId, Reason = "A mark is wrong" }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new ReopenMarkSheetCommand { ExamPaperId = paperId, Reason = "A mark is wrong" }));

        await SetUpAsync("Exam Correct Other", "exam-correct-other.localhost");
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new UnpublishExamTermCommand { ExamTermId = termId, Reason = "A mark is wrong" }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new ReopenMarkSheetCommand { ExamPaperId = paperId, Reason = "A mark is wrong" }));
    }

    [Test]
    public async Task ShouldListTheMarkSheetsOfEveryTermOfTheUsersCampusesOnly()
    {
        var setUp = await SetUpAsync("Exam Sheet List", "exam-sheet-list.localhost");
        var termId = await CreateTermAsync(setUp);
        await SeedAttendanceAsync(setUp);
        var paperId = await ApprovedPaperAsync(setUp, termId);

        var row = (await TestApp.SendAsync<IReadOnlyList<MarkSheetListItemDto>>(new GetMarkSheetListQuery())).ShouldHaveSingleItem();
        row.PaperId.ShouldBe(paperId);
        row.TermName.ShouldBe("Mid Term");
        row.ClassLevel.ShouldBe(ClassLevel.Class1);
        row.SectionNames.ShouldBe(["A"]);
        row.TeacherName.ShouldBe("Sara Teacher");
        row.SubmittedAt.ShouldNotBeNull();
        row.SubmittedByName.ShouldBeNull();
        row.Status.ShouldBe(MarkSheetStatus.Approved);

        // Someone with the right but no campus sees nothing, and another school sees nothing.
        await SignInWithExamsRightAsync(setUp, canExport: false, assignCampus: false);
        (await TestApp.SendAsync<IReadOnlyList<MarkSheetListItemDto>>(new GetMarkSheetListQuery())).ShouldBeEmpty();
        await SetUpAsync("Exam Sheet Other", "exam-sheet-other.localhost");
        (await TestApp.SendAsync<IReadOnlyList<MarkSheetListItemDto>>(new GetMarkSheetListQuery())).ShouldBeEmpty();
    }

    /// <summary>Adds a paper, sends its sheet for review and approves it. The principal is signed in afterwards.</summary>
    private static async Task<Guid> ApprovedPaperAsync(Setup setUp, Guid termId)
    {
        AsSubmitter(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });
        return paperId;
    }

    private static async Task CloseAsync(Setup setUp, DataLockSection section) =>
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = setUp.CampusPublicId, Section = section, CutoffDate = Today });

    private static async Task<IReadOnlyList<string?>> AuditDetailsAsync(SecurityAuditEventType eventType)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.SecurityAuditEvents.AsNoTracking().Where(e => e.EventType == eventType).Select(e => e.Details).ToListAsync();
    }

    private static async Task<Setup> SetUpAsync(string name, string domain, ModuleCode[]? modules = null)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, modules ?? [ModuleCode.Exams, ModuleCode.Students, ModuleCode.AcademicSetup]);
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

        // Two accounts, created once each: the submitter (an administrator who enters and submits) and the principal who reviews.
        var submitterId = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        var principalId = await TestApp.RunAsUserAsync(school.Id, $"principal@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);

        var ali = await AdmitAndEnrolAsync("Ali", offering.PublicId);
        var sara = await AdmitAndEnrolAsync("Sara", offering.PublicId);
        var zain = await AdmitAndEnrolAsync("Zain", offering.PublicId);

        return new Setup(school, await CampusPublicIdAsync(campusId), course.PublicId, scale.PublicId, ali, sara, zain, domain, submitterId, principalId);
    }

    [Test]
    public async Task ShouldPublishOnceEveryPaperIsApprovedAndShowOnlyTheApprovedMarks()
    {
        var setUp = await SetUpAsync("Exam Publish", "exam-publish.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        var assessmentId = (await DetailAsync(paperId)).AssessmentId;

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<IReadOnlyList<ExamResultRowDto>>(new GetExamResultsQuery { ExamTermId = termId }));

        await RecordAsync(assessmentId, setUp.Ali, 80m);
        await RecordAsync(assessmentId, setUp.Sara, 35m);
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });

        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId }));

        var results = await TestApp.SendAsync<IReadOnlyList<ExamResultRowDto>>(new GetExamResultsQuery { ExamTermId = termId });
        var ali = results.Single(r => r.StudentName == "Ali Khan");
        ali.Percentage.ShouldBe(80m);
        ali.Subjects.ShouldHaveSingleItem().Passed.ShouldBeTrue();
        var sara = results.Single(r => r.StudentName == "Sara Khan");
        sara.Subjects.ShouldHaveSingleItem().Passed.ShouldBeFalse();
        var zain = results.Single(r => r.StudentName == "Zain Khan");
        zain.Total.ShouldBe(0m);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId }));
        await Should.ThrowAsync<ValidationException>(() => RecordAsync(assessmentId, setUp.Zain, 50m));
    }

    [Test]
    public async Task ShouldQueueAResultsNoticeToAGuardianWhenTheTermIsPublished()
    {
        var setUp = await SetUpAsync("Exam Notice", "exam-notice.localhost");
        var guardian = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Hina", LastName = "Khan", UserType = UserType.Parent, Phone = "+15555550141" });
        await TestApp.SendAsync(new LinkStudentCommand { ParentId = guardian, StudentId = setUp.Ali });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand
        {
            ParentId = guardian,
            StudentId = setUp.Ali,
            HasLegalCustody = true,
            CanCollectStudent = true,
            ReceivesAcademicNotices = true,
            ReceivesFinancialNotices = false,
        });
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = setUp.Ali, CampusIds = [setUp.CampusPublicId] });
        var account = await StudentPortalFixtures.CreateStudentAccountAsync(setUp.School.Id, "exam-notice.localhost", "hina", guardian);
        AsSubmitter(setUp);

        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        var assessmentId = (await DetailAsync(paperId)).AssessmentId;
        await RecordAsync(assessmentId, setUp.Ali, 80m);
        await RecordAsync(assessmentId, setUp.Sara, 35m);
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });

        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });

        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(setUp.School.Id));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await context.OutboxMessages
            .CountAsync(m => m.RecipientAccountId == account && m.Channel == OutboxChannel.InApp && m.SourceKey.StartsWith("exam-results:")))
            .ShouldBe(1);
    }

    [Test]
    public async Task ShouldRefuseTheResultsOfATermUntilItIsPublished()
    {
        var setUp = await SetUpAsync("Exam Partial", "exam-partial.localhost");
        var termId = await CreateTermAsync(setUp);
        var approvedPaper = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = approvedPaper });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = approvedPaper });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<IReadOnlyList<ExamResultRowDto>>(new GetExamResultsQuery { ExamTermId = termId }));
    }

    [Test]
    public async Task ShouldDrawAStudentsReportCardForStaffOnlyOnceTheTermIsPublished()
    {
        var setUp = await SetUpAsync("Exam Staff Pdf", "exam-staff-pdf.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        var assessmentId = (await DetailAsync(paperId)).AssessmentId;
        await RecordAsync(assessmentId, setUp.Ali, 80m);
        await RecordAsync(assessmentId, setUp.Sara, 35m);
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetExamTermResultPdfQuery { ExamTermId = termId, StudentId = setUp.Ali }));

        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });
        var (content, fileName) = await TestApp.SendAsync<(byte[] Content, string FileName)>(
            new GetExamTermResultPdfQuery { ExamTermId = termId, StudentId = setUp.Ali });

        Encoding.ASCII.GetString(content, 0, 5).ShouldBe("%PDF-");
        fileName.ShouldStartWith("report-card-");
    }

    [Test]
    public async Task ShouldNotDrawAReportCardOfAnotherSchoolsTerm()
    {
        var mine = await SetUpAsync("Exam Pdf Mine", "exam-pdf-mine.localhost");
        var theirs = await SetUpAsync("Exam Pdf Theirs", "exam-pdf-theirs.localhost");
        var theirTerm = await CreateTermAsync(theirs);

        AsSubmitter(mine);
        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetExamTermResultPdfQuery { ExamTermId = theirTerm, StudentId = mine.Ali }));
    }

    [Test]
    public async Task ShouldRefuseTheStaffReportCardWhenTheExamsModuleIsOff()
    {
        var setUp = await SetUpAsync("Exam Pdf No Module", "exam-pdf-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetExamTermResultPdfQuery { ExamTermId = Guid.NewGuid(), StudentId = setUp.Ali }));
        refused.ModuleCode.ShouldBe(ModuleCode.Exams);
    }

    [Test]
    public async Task ShouldRefuseTheStaffReportCardForAUserNotAssignedToTheTermsCampus()
    {
        var setUp = await SetUpAsync("Exam Pdf Campus", "exam-pdf-campus.localhost");
        var termId = await CreateTermAsync(setUp);
        await SignInWithExamsRightAsync(setUp, canExport: true, assignCampus: false);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetExamTermResultPdfQuery { ExamTermId = termId, StudentId = setUp.Ali }));
    }

    [Test]
    public async Task ShouldRefuseTheStaffReportCardWithoutTheExportRight()
    {
        var setUp = await SetUpAsync("Exam Pdf No Export", "exam-pdf-no-export.localhost");
        var termId = await CreateTermAsync(setUp);
        await SignInWithExamsRightAsync(setUp, canExport: false, assignCampus: true);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetExamTermResultPdfQuery { ExamTermId = termId, StudentId = setUp.Ali }));
    }

    [Test]
    public async Task ShouldPackageOneReportCardPerStudentForStaffOnlyOnceTheTermIsPublished()
    {
        var setUp = await SetUpAsync("Exam Batch Zip", "exam-batch-zip.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        var assessmentId = (await DetailAsync(paperId)).AssessmentId;
        await RecordAsync(assessmentId, setUp.Ali, 80m);
        await RecordAsync(assessmentId, setUp.Sara, 35m);
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetExamTermReportCardsQuery { ExamTermId = termId }));

        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });
        var (content, fileName) = await TestApp.SendAsync<(byte[] Content, string FileName)>(new GetExamTermReportCardsQuery { ExamTermId = termId });

        fileName.ShouldBe($"report-cards-{termId:N}.zip");
        using var archive = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read);
        archive.Entries.Count.ShouldBe(3);
        foreach (var entry in archive.Entries)
        {
            entry.Name.ShouldEndWith(".pdf");
            using var reader = new BinaryReader(entry.Open());
            Encoding.ASCII.GetString(reader.ReadBytes(5)).ShouldBe("%PDF-");
        }
    }

    [Test]
    public async Task ShouldExportTheBroadsheetAsCsvWithTheApprovedMarksOnly()
    {
        var setUp = await SetUpAsync("Exam Broadsheet", "exam-broadsheet.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        var assessmentId = (await DetailAsync(paperId)).AssessmentId;
        await RecordAsync(assessmentId, setUp.Ali, 80m);
        await RecordAsync(assessmentId, setUp.Sara, 35m);
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });
        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });

        var (content, fileName) = await TestApp.SendAsync<(byte[] Content, string FileName)>(new GetExamTermBroadsheetQuery { ExamTermId = termId });

        fileName.ShouldBe($"broadsheet-{termId:N}.csv");
        // The byte order mark makes a spreadsheet read Arabic and Urdu names.
        content.Take(3).ShouldBe(new byte[] { 0xEF, 0xBB, 0xBF });
        var text = Encoding.UTF8.GetString(content).TrimStart('\uFEFF');
        var lines = text.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        lines[0].ShouldBe("Roll number,Admission number,Student,Math,Total,Maximum,Percentage,Grade,Grade points,Attendance %,Result");
        lines.ShouldContain(l => l.EndsWith(",Ali Khan,80,80,100,80,A,4,,Passed"));
        lines.ShouldContain(l => l.EndsWith(",Sara Khan,35,35,100,35,F,0,,Not passed"));
        lines.ShouldContain(l => l.EndsWith(",Zain Khan,Pending,0,100,,,,,Pending"));
    }

    [Test]
    public async Task ShouldNarrowTheBatchExportsToOneClassAndSection()
    {
        var setUp = await SetUpAsync("Exam Batch Section", "exam-batch-section.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        var assessmentId = (await DetailAsync(paperId)).AssessmentId;
        await RecordAsync(assessmentId, setUp.Ali, 80m);
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });
        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });
        var level = (await TestApp.SendAsync<IReadOnlyList<ExamResultRowDto>>(new GetExamResultsQuery { ExamTermId = termId }))[0].ClassLevel;
        var otherLevel = Enum.GetValues<ClassLevel>().First(l => l != level);

        (await BroadsheetRowsAsync(termId, level, null)).ShouldBe(3);
        (await BroadsheetRowsAsync(termId, level, "Nobody")).ShouldBe(0);
        (await BroadsheetRowsAsync(termId, otherLevel, null)).ShouldBe(0);

        var (content, _) = await TestApp.SendAsync<(byte[] Content, string FileName)>(
            new GetExamTermReportCardsQuery { ExamTermId = termId, ClassLevel = otherLevel });
        using var archive = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read);
        archive.Entries.ShouldBeEmpty();

        await Should.ThrowAsync<ValidationException>(() => BroadsheetRowsAsync(termId, level, new string('x', Section.NameMaxLength + 1)));
        await Should.ThrowAsync<ValidationException>(() => BroadsheetRowsAsync(termId, (ClassLevel)999, null));
    }

    private static async Task<int> BroadsheetRowsAsync(Guid termId, ClassLevel level, string? section)
    {
        var (content, _) = await TestApp.SendAsync<(byte[] Content, string FileName)>(
            new GetExamTermBroadsheetQuery { ExamTermId = termId, ClassLevel = level, SectionName = section });
        return Encoding.UTF8.GetString(content).Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length - 1;
    }

    [Test]
    public async Task ShouldStopAFormulaInAStudentsNameFromRunningInTheBroadsheet()
    {
        var setUp = await SetUpAsync("Exam Csv Formula", "exam-csv-formula.localhost");
        var offeringId = await ClassOfferingPublicIdAsync(setUp.School.Id);
        await AdmitAndEnrolAsync("=Eve", offeringId);
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);
        var assessmentId = (await DetailAsync(paperId)).AssessmentId;
        await RecordAsync(assessmentId, setUp.Ali, 80m);
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paperId });
        AsPrincipal(setUp);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paperId });
        await TestApp.SendAsync(new PublishExamTermCommand { ExamTermId = termId });

        var (content, _) = await TestApp.SendAsync<(byte[] Content, string FileName)>(new GetExamTermBroadsheetQuery { ExamTermId = termId });

        var lines = Encoding.UTF8.GetString(content).TrimStart('\uFEFF').Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        lines.ShouldContain(line => line.Contains(",'=Eve Khan,"));
        lines.ShouldNotContain(line => line.Contains(",=Eve"));
    }

    private static async Task<Guid> ClassOfferingPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.ClassOfferings.Where(o => o.SchoolId == schoolId).Select(o => o.PublicId).SingleAsync();
    }

    [Test]
    public async Task ShouldRefuseTheBatchExportsUntilTheTermIsPublished()
    {
        var setUp = await SetUpAsync("Exam Batch Unpublished", "exam-batch-unpublished.localhost");
        var termId = await CreateTermAsync(setUp);

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetExamTermBroadsheetQuery { ExamTermId = termId }));
    }

    [Test]
    public async Task ShouldNotExportAnotherSchoolsBatch()
    {
        var mine = await SetUpAsync("Exam Batch Mine", "exam-batch-mine.localhost");
        var theirs = await SetUpAsync("Exam Batch Theirs", "exam-batch-theirs.localhost");
        var theirTerm = await CreateTermAsync(theirs);

        AsSubmitter(mine);
        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetExamTermReportCardsQuery { ExamTermId = theirTerm }));
        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetExamTermBroadsheetQuery { ExamTermId = theirTerm }));
    }

    [Test]
    public async Task ShouldRefuseTheBatchExportsWithoutTheExportRightOrTheTermsCampus()
    {
        var setUp = await SetUpAsync("Exam Batch Denied", "exam-batch-denied.localhost");
        var termId = await CreateTermAsync(setUp);

        await SignInWithExamsRightAsync(setUp, canExport: false, assignCampus: true);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetExamTermReportCardsQuery { ExamTermId = termId }));

        await SignInWithExamsRightAsync(setUp, canExport: true, assignCampus: false);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetExamTermBroadsheetQuery { ExamTermId = termId }));
    }

    [Test]
    public async Task ShouldRefuseTheBatchExportsWhenTheExamsModuleIsOff()
    {
        var setUp = await SetUpAsync("Exam Batch No Module", "exam-batch-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<(byte[] Content, string FileName)>(new GetExamTermBroadsheetQuery { ExamTermId = Guid.NewGuid() }));
        refused.ModuleCode.ShouldBe(ModuleCode.Exams);
    }

    /// <summary>Signs in a staff account whose role gives View on the Exams module, with Export only when asked, and the campus only when asked.</summary>
    private static async Task SignInWithExamsRightAsync(Setup setUp, bool canExport, bool assignCampus)
    {
        var userId = await TestApp.RunAsUserAsync(setUp.School.Id, $"reader-{Guid.NewGuid():N}@{setUp.Domain}", TestApp.AdministratorPassword, []);
        Guid personPublicId;
        using (var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope())
        {
            TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            var role = SchoolRole.Create(setUp.School.Id, $"Exams reader {Guid.NewGuid():N}");
            context.SchoolRoles.Add(role);
            await context.SaveChangesAsync();

            var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Exams);
            var campus = await context.Campuses.SingleAsync(c => c.PublicId == setUp.CampusPublicId);
            context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView: true, canCreate: false, canEdit: false, canDelete: false, canApprove: false, canExport: canExport, canViewHistory: false));
            context.AccountRoles.Add(AccountRole.Create(setUp.School.Id, userId, role.Id));

            var person = UserDetails.Create(setUp.School.Id, "Reader", null, "Office", UserType.Staff, null);
            context.UserDetails.Add(person);
            await context.SaveChangesAsync();
            personPublicId = person.PublicId;

            var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
            user.UserDetailsId = person.Id;
            await userManager.UpdateAsync(user);
        }

        if (assignCampus)
        {
            AsSubmitter(setUp);
            await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = personPublicId, CampusIds = [setUp.CampusPublicId] });
        }
        TestApp.RunAsExistingUser(setUp.School.Id, userId, []);
    }

    [Test]
    public async Task ShouldLetATeacherOpenOnlyTheMarkSheetsOfTheirOwnCourses()
    {
        var setUp = await SetUpAsync("Exam Owner", "exam-owner.localhost");
        var termId = await CreateTermAsync(setUp);
        var paperId = await CreatePaperAsync(setUp, termId, 100m, 40m, 20m);

        await SignInAsTeacherAsync(setUp, courseTeacher: true);
        (await DetailAsync(paperId)).CourseName.ShouldBe("Math");

        await SignInAsTeacherAsync(setUp, courseTeacher: false);
        await Should.ThrowAsync<ForbiddenAccessException>(() => DetailAsync(paperId));
    }

    private static async Task SignInAsTeacherAsync(Setup setUp, bool courseTeacher)
    {
        var userId = await TestApp.RunAsUserAsync(setUp.School.Id, $"teacher-{Guid.NewGuid():N}@{setUp.Domain}", TestApp.AdministratorPassword, []);
        Guid personPublicId;
        using (var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope())
        {
            TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            var role = SchoolRole.Create(setUp.School.Id, $"Teaching {Guid.NewGuid():N}");
            context.SchoolRoles.Add(role);
            await context.SaveChangesAsync();
            var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Exams);
            var campus = await context.Campuses.SingleAsync(c => c.PublicId == setUp.CampusPublicId);
            context.RolePermissions.Add(RolePermission.Create(role, module, campus, true, true, false, false, false, false, false, false));
            context.AccountRoles.Add(AccountRole.Create(setUp.School.Id, userId, role.Id));

            var person = courseTeacher
                ? await context.UserDetails.SingleAsync(u => u.SchoolId == setUp.School.Id && u.FirstName == "Sara" && u.UserType == UserType.Teacher)
                : UserDetails.Create(setUp.School.Id, "Other", null, "Teacher", UserType.Teacher, null);
            if (!courseTeacher)
            {
                context.UserDetails.Add(person);
            }

            await context.SaveChangesAsync();
            personPublicId = person.PublicId;

            var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
            user.UserDetailsId = person.Id;
            await userManager.UpdateAsync(user);
        }

        AsSubmitter(setUp);
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = personPublicId, CampusIds = [setUp.CampusPublicId] });
        TestApp.RunAsExistingUser(setUp.School.Id, userId, []);
    }

    private static void AsSubmitter(Setup setUp) => TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);

    private static void AsPrincipal(Setup setUp) => TestApp.RunAsExistingUser(setUp.School.Id, setUp.PrincipalId, [Roles.Administrator]);

    private static async Task<Guid> CreateTermAsync(Setup setUp)
    {
        AsSubmitter(setUp);
        return await TestApp.SendAsync<Guid>(new CreateExamTermCommand
        {
            CampusId = setUp.CampusPublicId,
            Name = "Mid Term",
            AcademicYear = "2026-27",
            GradingScaleId = setUp.GradingScaleId,
        });
    }

    private static async Task<Guid> CreatePaperAsync(Setup setUp, Guid termId, decimal maximum, decimal passing, decimal weight) =>
        await TestApp.SendAsync<Guid>(new CreateExamPaperCommand
        {
            ExamTermId = termId,
            CourseId = setUp.CourseId,
            PaperDate = Today,
            MaximumMarks = maximum,
            PassingMarks = passing,
            Weight = weight,
        });

    private static async Task RecordAsync(Guid assessmentId, Guid student, decimal value) =>
        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessmentId, StudentId = student, Value = value });

    private static async Task<MarkSheetDetailDto> DetailAsync(Guid paperId) =>
        await TestApp.SendAsync<MarkSheetDetailDto>(new GetMarkSheetQuery { ExamPaperId = paperId });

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
