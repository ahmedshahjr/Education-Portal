using EducationPortal.Application.Homework.Commands.UploadWorksheet;
using EducationPortal.Application.Parents.Queries.GetMyChildLeaveRequests;
using EducationPortal.Application.Parents.Queries.GetMyChildSummaries;
using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Application.Homework.Commands.MarkHomeworkCompletion;
using EducationPortal.Application.Homework.Commands.PublishAssignment;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Parents.Commands.LinkStudent;
using EducationPortal.Application.Parents.Commands.SetGuardianAuthority;
using EducationPortal.Application.Parents.Queries.GetMyChildAttendance;
using EducationPortal.Application.Parents.Queries.GetMyChildHomework;
using EducationPortal.Application.Parents.Queries.GetMyChildHomeworkFile;
using EducationPortal.Application.Parents.Queries.GetMyChildHomeworkFiles;
using EducationPortal.Application.Parents.Queries.GetMyChildHomeworkWorksheet;
using EducationPortal.Application.StudentPortal.Commands.SubmitMyHomework;
using EducationPortal.Application.StudentPortal.Commands.UploadMyHomeworkFile;
using EducationPortal.Application.StudentPortal.Queries.GetMyAttendanceSummary;
using EducationPortal.Application.StudentPortal.Queries.GetMyHomework;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Parents;

/// <summary>
/// A parent's view of one linked child (EDP-65). A parent reads a child's homework and attendance only when linked to that child
/// with academic notices on (SEC-AUTHZ-04). Another child, an unlinked child and a module that is off are all refused.
/// </summary>
public class ParentPortalAcademicTests : TestBase
{
    private static readonly DateTimeOffset Published = new(DateTime.UtcNow.Date, TimeSpan.Zero);

    [Test]
    public async Task ShouldShowTheParentTheHomeworkOfTheLinkedChildsClassOnly()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Homework", "parent-homework.localhost");
        await TestApp.SendAsync<Guid>(Publish(setUp.MathCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var homework = await TestApp.SendAsync<IReadOnlyList<ChildHomeworkDto>>(new GetMyChildHomeworkQuery { StudentId = setUp.AliId });

        homework.ShouldHaveSingleItem().Title.ShouldBe("Fractions worksheet");
    }

    [Test]
    public async Task ShouldShowTheParentTheTeachersVerdictAndALateHandInOfTheLinkedChild()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Verdict", "parent-verdict.localhost");
        var assignmentId = await PublishEssayAsync(setUp);
        await TestApp.SendAsync(new MarkHomeworkCompletionCommand { AssignmentId = assignmentId, StudentId = setUp.AliId, Completion = HomeworkCompletion.Completed });

        var childAccountId = await StudentPortalFixtures.CreateStudentAccountAsync(setUp.School.Id, "parent-verdict.localhost", "ali", setUp.AliId);
        TestApp.RunAsExistingUser(setUp.School.Id, childAccountId, [Roles.Administrator]);
        await TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = assignmentId });
        await StudentPortalFixtures.MoveDueDateToYesterdayAsync(assignmentId);

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var homework = await TestApp.SendAsync<IReadOnlyList<ChildHomeworkDto>>(new GetMyChildHomeworkQuery { StudentId = setUp.AliId });

        var item = homework.ShouldHaveSingleItem();
        item.Completion.ShouldBe(HomeworkCompletion.Completed);
        item.IsLate.ShouldBeTrue();
    }

    [Test]
    public async Task ShouldShowNoVerdictAndNoLateTagWhenTheTeacherHasNotMarkedTheChild()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent No Verdict", "parent-no-verdict.localhost");
        await PublishEssayAsync(setUp);

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var homework = await TestApp.SendAsync<IReadOnlyList<ChildHomeworkDto>>(new GetMyChildHomeworkQuery { StudentId = setUp.AliId });

        var item = homework.ShouldHaveSingleItem();
        item.Completion.ShouldBeNull();
        item.IsLate.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldRefuseTheHomeworkOfAChildNotLinkedToTheParent()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Unlinked", "parent-unlinked.localhost");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<ChildHomeworkDto>>(new GetMyChildHomeworkQuery { StudentId = setUp.ZaraId }));
    }

    [Test]
    public async Task ShouldRefuseAChildWhoseParentNoLongerReceivesAcademicNotices()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Notices Off", "parent-notices-off.localhost");
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        await TestApp.SendAsync(new SetGuardianAuthorityCommand
        {
            ParentId = setUp.ParentPublicId,
            StudentId = setUp.AliId,
            HasLegalCustody = true,
            CanCollectStudent = true,
            ReceivesAcademicNotices = false,
            ReceivesFinancialNotices = true,
        });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<ChildHomeworkDto>>(new GetMyChildHomeworkQuery { StudentId = setUp.AliId }));
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<MySectionAttendanceDto>>(new GetMyChildAttendanceQuery { StudentId = setUp.AliId }));
    }

    [Test]
    public async Task ShouldRefuseLeaveRequestsAndReportTheFlagsWhenAcademicNoticesAreOff()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Leave Off", "parent-leave-off.localhost", ParentFixtures.ModulesWithParentCommunication);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        await TestApp.SendAsync(new SetGuardianAuthorityCommand
        {
            ParentId = setUp.ParentPublicId,
            StudentId = setUp.AliId,
            HasLegalCustody = true,
            CanCollectStudent = true,
            ReceivesAcademicNotices = false,
            ReceivesFinancialNotices = true,
        });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<MyChildLeaveRequestDto>>(new GetMyChildLeaveRequestsQuery { StudentId = setUp.AliId }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => ParentFixtures.ApplyLeaveForAliAsync(setUp));

        var summaries = await TestApp.SendAsync<IReadOnlyList<MyChildSummaryDto>>(new GetMyChildSummariesQuery());
        var ali = summaries.Single(c => c.Id == setUp.AliId);
        ali.ReceivesAcademicNotices.ShouldBeFalse();
        ali.ReceivesFinancialNotices.ShouldBeTrue();
    }

    [Test]
    public async Task ShouldShowAnEmptyAttendanceListWhenNoRegisterIsSaved()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Attendance", "parent-attendance.localhost");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var attendance = await TestApp.SendAsync<IReadOnlyList<MySectionAttendanceDto>>(new GetMyChildAttendanceQuery { StudentId = setUp.AliId });

        attendance.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseTheHomeworkWhenTheLmsModuleIsOff()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Lms Off", "parent-lms-off.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.Attendance]);

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<IReadOnlyList<ChildHomeworkDto>>(new GetMyChildHomeworkQuery { StudentId = setUp.AliId }));
        refused.ModuleCode.ShouldBe(ModuleCode.Lms);
    }

    [Test]
    public async Task ShouldLetTheParentListAndDownloadTheHomeworkFileTheLinkedChildUploaded()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Homework File", "parent-homework-file.localhost");
        var assignmentId = await PublishEssayAsync(setUp);
        await UploadAsChildAsync(setUp, "parent-homework-file.localhost", setUp.AliId, "ali", assignmentId, "essay.pdf");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var files = await TestApp.SendAsync<IReadOnlyList<HomeworkFileInfoDto>>(new GetMyChildHomeworkFilesQuery { StudentId = setUp.AliId, AssignmentId = assignmentId });
        var listed = files.ShouldHaveSingleItem();
        listed.FileName.ShouldBe("essay.pdf");

        var file = await TestApp.SendAsync<HomeworkFileDto>(new GetMyChildHomeworkFileQuery { StudentId = setUp.AliId, AssignmentId = assignmentId, FileId = listed.Id });
        file.FileName.ShouldBe("essay.pdf");
        file.Content.ShouldBe(PdfBytes);
    }

    [Test]
    public async Task ShouldRefuseTheHomeworkFileOfAChildNotLinkedToTheParent()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Homework File Refused", "parent-homework-file-refused.localhost");
        var assignmentId = await PublishEssayAsync(setUp);
        await UploadAsChildAsync(setUp, "parent-homework-file-refused.localhost", setUp.ZaraId, "zara", assignmentId, "zara.pdf");

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<HomeworkFileInfoDto>>(new GetMyChildHomeworkFilesQuery { StudentId = setUp.ZaraId, AssignmentId = assignmentId }));
    }

    [Test]
    public async Task ShouldShowTheTeachersWorksheetsAndLetTheParentDownloadOne()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Worksheet", "parent-worksheet.localhost");
        var assignmentId = await PublishEssayAsync(setUp);
        await TestApp.SendAsync(new UploadWorksheetCommand { AssignmentId = assignmentId, FileName = "sheet.pdf", Content = PdfBytes });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var homework = await TestApp.SendAsync<IReadOnlyList<ChildHomeworkDto>>(new GetMyChildHomeworkQuery { StudentId = setUp.AliId });
        var sheet = homework.Single(h => h.Id == assignmentId).Worksheets.ShouldHaveSingleItem();
        sheet.FileName.ShouldBe("sheet.pdf");

        var file = await TestApp.SendAsync<HomeworkFileDto>(new GetMyChildHomeworkWorksheetQuery { StudentId = setUp.AliId, AssignmentId = assignmentId, WorksheetId = sheet.Id });
        file.Content.ShouldBe(PdfBytes);

        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<HomeworkFileDto>(new GetMyChildHomeworkWorksheetQuery { StudentId = setUp.AliId, AssignmentId = assignmentId, WorksheetId = Guid.NewGuid() }));
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<HomeworkFileDto>(new GetMyChildHomeworkWorksheetQuery { StudentId = setUp.ZaraId, AssignmentId = assignmentId, WorksheetId = sheet.Id }));
    }

    private static readonly byte[] PdfBytes = [.. "%PDF-1.4\n%parent homework\n"u8];

    /// <summary>Publishes the "Essay" homework in the Math course, as the school's submitter.</summary>
    private static Task<Guid> PublishEssayAsync(ParentSetup setUp) =>
        TestApp.SendAsync<Guid>(Publish(setUp.MathCourseId, setUp.CampusId, "Essay", Published.AddDays(3)));

    /// <summary>Uploads one PDF for the homework as the given child, then returns to the school's submitter.</summary>
    private static async Task UploadAsChildAsync(ParentSetup setUp, string domain, Guid childId, string login, Guid assignmentId, string fileName)
    {
        var childAccountId = await StudentPortalFixtures.CreateStudentAccountAsync(setUp.School.Id, domain, login, childId);
        TestApp.RunAsExistingUser(setUp.School.Id, childAccountId, [Roles.Administrator]);
        await TestApp.SendAsync(new UploadMyHomeworkFileCommand { AssignmentId = assignmentId, FileName = fileName, Content = PdfBytes });
    }

    private static PublishAssignmentCommand Publish(Guid courseId, Guid campusId, string title, DateTimeOffset dueAt) =>
        StudentPortalFixtures.PublishDigitalHomework(courseId, campusId, title, Published, dueAt);

}
