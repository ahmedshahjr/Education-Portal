using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Homework.Commands.ArchiveAssignment;
using EducationPortal.Application.Homework.Commands.GradeAssignment;
using EducationPortal.Application.Homework.Commands.PublishAssignment;
using EducationPortal.Application.Homework.Commands.UploadWorksheet;
using EducationPortal.Application.Homework.Queries.GetAssignmentWorksheets;
using EducationPortal.Application.StudentPortal.Queries.GetMyHomeworkWorksheet;
using EducationPortal.Application.StudentPortal.Queries.GetMyHomeworkWorksheets;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Homework.Queries.GetSubmissionFile;
using EducationPortal.Application.StudentPortal.Commands.SubmitMyHomework;
using EducationPortal.Application.StudentPortal.Commands.UploadMyHomeworkFile;
using EducationPortal.Application.StudentPortal.Queries.GetMyHomeworkFile;
using FluentValidation;
using EducationPortal.Application.StudentPortal.Queries.GetMyHomework;
using EducationPortal.Domain.Academics;
using EducationPortal.Application.StudentStatusChanges.Commands.ChangeStudentStatus;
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
/// A student's homework (EDP-64). A student sees the assignments of the classes they are enrolled in, never another class's, and a
/// school without the LMS module refuses the request.
/// </summary>
public class GetMyHomeworkTests : TestBase
{
    private static readonly DateTimeOffset Published = new(DateTime.UtcNow.Date, TimeSpan.Zero);

    private sealed record Setup(EntityIds School, Guid EnrolledCourseId, Guid OtherCourseId, Guid CampusId, Guid Ali, string SubmitterId, IReadOnlyDictionary<Guid, string> StudentAccounts, Guid EnrolledClassId);

    [Test]
    public async Task ShouldShowTheStudentOnlyTheHomeworkOfTheirOwnClass()
    {
        var setUp = await SetUpAsync("Homework Mine", "homework-mine.localhost");
        await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));
        await TestApp.SendAsync<Guid>(Publish(setUp.OtherCourseId, setUp.CampusId, "Other class essay", Published.AddDays(1)));

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        var mine = await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery());

        var item = mine.ShouldHaveSingleItem();
        item.Title.ShouldBe("Fractions worksheet");
        item.CourseId.ShouldBe(setUp.EnrolledCourseId);
        item.CourseName.ShouldBe("Math");
        item.DueAt.ShouldBe(Published.AddDays(3));
    }

    [Test]
    public async Task ShouldHideArchivedHomeworkFromTheStudent()
    {
        var setUp = await SetUpAsync("Homework Archived", "homework-archived.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Old worksheet", Published.AddDays(3)));
        await TestApp.SendAsync(new ArchiveAssignmentCommand { AssignmentId = assignmentId });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        var mine = await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery());

        mine.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseAStudentWhoHasBeenWithdrawn()
    {
        var setUp = await SetUpAsync("Homework Withdrawn", "homework-withdrawn.localhost");
        await TestApp.SendAsync<StudentStatusChangeDto>(new ChangeStudentStatusCommand
        {
            StudentId = setUp.Ali,
            Status = StudentStatus.Withdrawn,
            Reason = "Family moved",
            EffectiveDate = DateOnly.FromDateTime(DateTime.UtcNow),
        });
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery()));
    }

    [Test]
    public async Task ShouldRefuseAHandInAndAFileAfterTheDueDate()
    {
        var setUp = await SetUpAsync("Homework Late", "homework-late.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(StudentPortalFixtures.PublishDigitalHomework(
            setUp.EnrolledCourseId, setUp.CampusId, "Late worksheet", Published.AddDays(-3), Published.AddDays(-1)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = assignmentId }));
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new UploadMyHomeworkFileCommand { AssignmentId = assignmentId, FileName = "work.pdf", Content = "%PDF-1.4"u8.ToArray() }));
        var mine = await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery());
        mine.ShouldHaveSingleItem().SubmittedAt.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseTheHomeworkWhenTheLmsModuleIsOff()
    {
        var setUp = await SetUpAsync("Homework No Module", "homework-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery()));
        refused.ModuleCode.ShouldBe(ModuleCode.Lms);
    }

    [Test]
    public async Task ShouldRecordTheStudentsHandInAndShowItInTheList()
    {
        var setUp = await SetUpAsync("Homework Hand In", "homework-hand-in.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        await TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = assignmentId });

        var item = (await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery())).ShouldHaveSingleItem();
        item.SubmittedAt.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldKeepTheFirstHandInTimeWhenTheStudentMarksItAgain()
    {
        var setUp = await SetUpAsync("Homework Hand In Again", "homework-hand-in-again.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        await TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = assignmentId });
        var first = (await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery())).ShouldHaveSingleItem().SubmittedAt;

        await TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = assignmentId });

        var again = (await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery())).ShouldHaveSingleItem().SubmittedAt;
        again.ShouldBe(first);
    }

    [Test]
    public async Task ShouldShowTheStudentsOwnStatusMarkAndFeedback()
    {
        var setUp = await SetUpAsync("Homework Status", "homework-status.localhost");
        var handedIn = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)) with { MaxMarks = 10m });
        await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Decimals worksheet", Published.AddYears(1)) with { MaxMarks = 10m });
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        var pending = await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery());
        pending.Single(i => i.Title == "Decimals worksheet").Status.ShouldBe(HomeworkStatus.Pending);
        await TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = handedIn });
        var submitted = (await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery())).Single(i => i.Title == "Fractions worksheet");
        submitted.Status.ShouldBe(HomeworkStatus.Submitted);
        submitted.Score.ShouldBeNull();

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        await TestApp.SendAsync(new GradeAssignmentCommand { AssignmentId = handedIn, StudentId = setUp.Ali, Score = 8, Feedback = "Good work" });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        var graded = (await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery())).Single(i => i.Title == "Fractions worksheet");
        graded.ShouldSatisfyAllConditions(
            i => i.Status.ShouldBe(HomeworkStatus.Graded),
            i => i.Score.ShouldBe(8m),
            i => i.MaxMarks.ShouldBe(10m),
            i => i.Feedback.ShouldBe("Good work"));
    }

    [Test]
    public async Task ShouldNotShowAnotherStudentsMarkOrFeedback()
    {
        const string domain = "homework-others-mark.localhost";
        var setUp = await SetUpAsync("Homework Others Mark", domain);
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)) with { MaxMarks = 10m });

        var zara = await StudentPortalFixtures.AdmitAndEnrolAsync("Zara", setUp.EnrolledClassId);
        var zaraAccount = await StudentPortalFixtures.CreateStudentAccountAsync(setUp.School.Id, domain, "zara", zara);
        TestApp.RunAsExistingUser(setUp.School.Id, zaraAccount, [Roles.Administrator]);
        await TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = assignmentId });
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        await TestApp.SendAsync(new GradeAssignmentCommand { AssignmentId = assignmentId, StudentId = zara, Score = 9, Feedback = "Excellent" });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        var ali = (await TestApp.SendAsync<IReadOnlyList<MyHomeworkDto>>(new GetMyHomeworkQuery())).ShouldHaveSingleItem();
        ali.SubmittedAt.ShouldBeNull();
        ali.Status.ShouldNotBe(HomeworkStatus.Graded);
        ali.Score.ShouldBeNull();
        ali.Feedback.ShouldBeNull();
    }

    [Test]
    public async Task ShouldLetTheClassStudentDownloadTheWorksheetTheTeacherAttached()
    {
        var setUp = await SetUpAsync("Worksheet Download", "worksheet-download.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        await TestApp.SendAsync(new UploadWorksheetCommand { AssignmentId = assignmentId, FileName = "sheet.pdf", Content = PdfBytes });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        var listed = (await TestApp.SendAsync<IReadOnlyList<HomeworkFileInfoDto>>(new GetMyHomeworkWorksheetsQuery { AssignmentId = assignmentId })).ShouldHaveSingleItem();
        listed.FileName.ShouldBe("sheet.pdf");
        listed.ContentType.ShouldBe("application/pdf");

        var file = await TestApp.SendAsync<HomeworkFileDto>(new GetMyHomeworkWorksheetQuery { AssignmentId = assignmentId, WorksheetId = listed.Id });
        file.Content.ShouldBe(PdfBytes);
    }

    [Test]
    public async Task ShouldRefuseTheWorksheetsOfAnotherClass()
    {
        var setUp = await SetUpAsync("Worksheet Other Class", "worksheet-other-class.localhost");
        var otherAssignment = await TestApp.SendAsync<Guid>(Publish(setUp.OtherCourseId, setUp.CampusId, "Other class essay", Published.AddDays(1)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        await TestApp.SendAsync(new UploadWorksheetCommand { AssignmentId = otherAssignment, FileName = "essay.pdf", Content = PdfBytes });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<HomeworkFileInfoDto>>(new GetMyHomeworkWorksheetsQuery { AssignmentId = otherAssignment }));
    }

    [Test]
    public async Task ShouldRefuseAnInfectedWorksheetAndStoreNothing()
    {
        var setUp = await SetUpAsync("Worksheet Infected", "worksheet-infected.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        byte[] infected = [.. PdfBytes, .. System.Text.Encoding.ASCII.GetBytes(HomeworkFileScannerFake.EicarTestString)];

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() =>
            TestApp.SendAsync(new UploadWorksheetCommand { AssignmentId = assignmentId, FileName = "virus.pdf", Content = infected }));
        var stored = await TestApp.SendAsync<IReadOnlyList<HomeworkFileInfoDto>>(new GetAssignmentWorksheetsQuery { AssignmentId = assignmentId });
        stored.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldKeepThreeWorksheetsAndRefuseAFourth()
    {
        var setUp = await SetUpAsync("Worksheet Limit", "worksheet-limit.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        for (var i = 1; i <= 3; i++)
        {
            await TestApp.SendAsync(new UploadWorksheetCommand { AssignmentId = assignmentId, FileName = $"sheet {i}.pdf", Content = PdfBytes });
        }

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() =>
            TestApp.SendAsync(new UploadWorksheetCommand { AssignmentId = assignmentId, FileName = "sheet 4.pdf", Content = PdfBytes }));
        (await TestApp.SendAsync<IReadOnlyList<HomeworkFileInfoDto>>(new GetAssignmentWorksheetsQuery { AssignmentId = assignmentId })).Count.ShouldBe(3);
    }

    [Test]
    public async Task ShouldRefuseTheWorksheetsWhenTheLmsModuleIsOff()
    {
        var setUp = await SetUpAsync("Worksheet No Module", "worksheet-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<IReadOnlyList<HomeworkFileInfoDto>>(new GetMyHomeworkWorksheetsQuery { AssignmentId = Guid.NewGuid() }));
        refused.ModuleCode.ShouldBe(ModuleCode.Lms);
    }

    [Test]
    public async Task ShouldRefuseAHandInForHomeworkOfAnotherClass()
    {
        var setUp = await SetUpAsync("Homework Other Class", "homework-other-class.localhost");
        var otherAssignment = await TestApp.SendAsync<Guid>(Publish(setUp.OtherCourseId, setUp.CampusId, "Other class essay", Published.AddDays(1)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = otherAssignment }));
    }

    [Test]
    public async Task ShouldRefuseAHandInWhenTheLmsModuleIsOff()
    {
        var setUp = await SetUpAsync("Homework Hand In No Module", "homework-hand-in-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new SubmitMyHomeworkCommand { AssignmentId = Guid.NewGuid() }));
        refused.ModuleCode.ShouldBe(ModuleCode.Lms);
    }

    private static readonly byte[] PdfBytes = [.. "%PDF-1.4\n%fake homework\n"u8];
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x00];

    [Test]
    public async Task ShouldStoreTheStudentsFileAndReturnItForDownload()
    {
        var setUp = await SetUpAsync("Homework File Store", "homework-file-store.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        await TestApp.SendAsync(new UploadMyHomeworkFileCommand { AssignmentId = assignmentId, FileName = "../my work.pdf", Content = PdfBytes });

        var file = await TestApp.SendAsync<HomeworkFileDto>(new GetMyHomeworkFileQuery { AssignmentId = assignmentId, FileId = await FirstFileIdAsync(assignmentId) });
        file.ContentType.ShouldBe("application/pdf");
        file.FileName.ShouldBe("my work.pdf");
        file.Content.ShouldBe(PdfBytes);
    }

    [Test]
    public async Task ShouldRefuseAWordDocumentBecauseOnlyPdfAndImagesAreAllowed()
    {
        var setUp = await SetUpAsync("Homework File Word", "homework-file-word.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Essay", Published.AddDays(3)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() =>
            TestApp.SendAsync(new UploadMyHomeworkFileCommand { AssignmentId = assignmentId, FileName = "essay.docx", Content = WordBytes("word/document.xml") }));
    }

    [Test]
    public async Task ShouldRefuseAZipArchiveThatIsNotAWordDocument()
    {
        var setUp = await SetUpAsync("Homework File Zip", "homework-file-zip.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Archive", Published.AddDays(3)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() =>
            TestApp.SendAsync(new UploadMyHomeworkFileCommand { AssignmentId = assignmentId, FileName = "archive.docx", Content = WordBytes("notes.txt") }));
    }

    /// <summary>A minimal zip archive with one entry. A Word document is a zip archive, and Word files are refused.</summary>
    private static byte[] WordBytes(string entryName)
    {
        using var buffer = new MemoryStream();
        using (var archive = new System.IO.Compression.ZipArchive(buffer, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
        {
            using var entry = archive.CreateEntry(entryName).Open();
            entry.Write("<w:document/>"u8);
        }

        return buffer.ToArray();
    }

    [Test]
    public async Task ShouldKeepUpToThreeFilesAndRefuseAFourth()
    {
        var setUp = await SetUpAsync("Homework File Limit", "homework-file-limit.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        await TestApp.SendAsync(new UploadMyHomeworkFileCommand { AssignmentId = assignmentId, FileName = "first.pdf", Content = PdfBytes });
        await TestApp.SendAsync(new UploadMyHomeworkFileCommand { AssignmentId = assignmentId, FileName = "second.png", Content = PngBytes });
        await TestApp.SendAsync(new UploadMyHomeworkFileCommand { AssignmentId = assignmentId, FileName = "third.pdf", Content = PdfBytes });

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() =>
            TestApp.SendAsync(new UploadMyHomeworkFileCommand { AssignmentId = assignmentId, FileName = "fourth.png", Content = PngBytes }));

        var files = await TestApp.SendAsync<IReadOnlyList<HomeworkFileInfoDto>>(new GetMyHomeworkFilesQuery { AssignmentId = assignmentId });
        files.Select(f => f.FileName).ShouldBe(new[] { "first.pdf", "second.png", "third.pdf" });
        var second = await TestApp.SendAsync<HomeworkFileDto>(new GetMyHomeworkFileQuery { AssignmentId = assignmentId, FileId = files[1].Id });
        second.ContentType.ShouldBe("image/png");
        second.Content.ShouldBe(PngBytes);
    }

    [Test]
    public async Task ShouldAcceptAWebPFileAndReturnItWithItsType()
    {
        var setUp = await SetUpAsync("Homework WebP", "homework-webp.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Poster", Published.AddDays(3)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        byte[] webP = [.. "RIFF"u8, 0x10, 0x00, 0x00, 0x00, .. "WEBPVP8 "u8, 0x00, 0x00, 0x00, 0x00];

        await TestApp.SendAsync(new UploadMyHomeworkFileCommand { AssignmentId = assignmentId, FileName = "poster.webp", Content = webP });

        var file = await TestApp.SendAsync<HomeworkFileDto>(new GetMyHomeworkFileQuery { AssignmentId = assignmentId, FileId = await FirstFileIdAsync(assignmentId) });
        file.ContentType.ShouldBe("image/webp");
        file.Content.ShouldBe(webP);
    }

    [Test]
    public async Task ShouldRefuseAFileThatIsInfectedAndStoreNothing()
    {
        var setUp = await SetUpAsync("Homework File Infected", "homework-file-infected.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        byte[] infected = [.. PdfBytes, .. System.Text.Encoding.ASCII.GetBytes(HomeworkFileScannerFake.EicarTestString)];

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() =>
            TestApp.SendAsync(new UploadMyHomeworkFileCommand { AssignmentId = assignmentId, FileName = "virus.pdf", Content = infected }));
        var files = await TestApp.SendAsync<IReadOnlyList<HomeworkFileInfoDto>>(new GetMyHomeworkFilesQuery { AssignmentId = assignmentId });
        files.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseAFileThatIsNotAPdfPngOrJpegOrIsTooLarge()
    {
        var validator = new UploadMyHomeworkFileCommandValidator();
        var assignmentId = Guid.NewGuid();

        var notAllowed = await validator.ValidateAsync(new UploadMyHomeworkFileCommand { AssignmentId = assignmentId, FileName = "notes.exe", Content = "MZ fake program"u8.ToArray() });
        notAllowed.IsValid.ShouldBeFalse();
        notAllowed.Errors.Any(e => e.PropertyName == nameof(UploadMyHomeworkFileCommand.Content)).ShouldBeTrue();

        var tooLarge = await validator.ValidateAsync(new UploadMyHomeworkFileCommand { AssignmentId = assignmentId, Content = [.. PdfBytes, .. new byte[HomeworkFileRules.MaxBytes]] });
        tooLarge.IsValid.ShouldBeFalse();
        tooLarge.Errors.Any(e => e.PropertyName == nameof(UploadMyHomeworkFileCommand.Content)).ShouldBeTrue();
    }

    [Test]
    public async Task ShouldRefuseAnUploadForAnotherClassesHomework()
    {
        var setUp = await SetUpAsync("Homework File Other Class", "homework-file-other-class.localhost");
        var otherAssignment = await TestApp.SendAsync<Guid>(Publish(setUp.OtherCourseId, setUp.CampusId, "Other class essay", Published.AddDays(1)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync(new UploadMyHomeworkFileCommand { AssignmentId = otherAssignment, Content = PdfBytes }));
    }

    [Test]
    public async Task ShouldRefuseAnUploadWhenTheLmsModuleIsOff()
    {
        var setUp = await SetUpAsync("Homework File No Module", "homework-file-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync(new UploadMyHomeworkFileCommand { AssignmentId = Guid.NewGuid(), Content = PdfBytes }));
        refused.ModuleCode.ShouldBe(ModuleCode.Lms);
    }

    [Test]
    public async Task ShouldLetTheCourseTeacherDownloadTheStudentsFile()
    {
        var setUp = await SetUpAsync("Homework File Teacher", "homework-file-teacher.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        await TestApp.SendAsync(new UploadMyHomeworkFileCommand { AssignmentId = assignmentId, FileName = "work.png", Content = PngBytes });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);
        var fileId = await FirstFileIdAsync(assignmentId);
        var file = await TestApp.SendAsync<HomeworkFileDto>(new GetSubmissionFileQuery { AssignmentId = assignmentId, StudentId = setUp.Ali, FileId = fileId });

        file.ContentType.ShouldBe("image/png");
        file.FileName.ShouldBe("work.png");
        file.Content.ShouldBe(PngBytes);
    }

    [Test]
    public async Task ShouldReportNoFileWhenTheStudentHandedNothingIn()
    {
        var setUp = await SetUpAsync("Homework File Nothing", "homework-file-nothing.localhost");
        var assignmentId = await TestApp.SendAsync<Guid>(Publish(setUp.EnrolledCourseId, setUp.CampusId, "Fractions worksheet", Published.AddDays(3)));

        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<HomeworkFileDto>(new GetSubmissionFileQuery { AssignmentId = assignmentId, StudentId = setUp.Ali }));
    }

    [Test]
    public async Task ShouldRefuseTheTeacherDownloadWhenTheLmsModuleIsOff()
    {
        var setUp = await SetUpAsync("Homework File Teacher No Module", "homework-file-teacher-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.StudentAccounts[setUp.Ali], [Roles.Administrator]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<HomeworkFileDto>(new GetSubmissionFileQuery { AssignmentId = Guid.NewGuid(), StudentId = setUp.Ali }));
        refused.ModuleCode.ShouldBe(ModuleCode.Lms);
    }

    /// <summary>The id of the first file the signed-in student uploaded for the homework.</summary>
    private static async Task<Guid> FirstFileIdAsync(Guid assignmentId)
    {
        var files = await TestApp.SendAsync<IReadOnlyList<HomeworkFileInfoDto>>(new GetMyHomeworkFilesQuery { AssignmentId = assignmentId });
        return files[0].Id;
    }

    private static PublishAssignmentCommand Publish(Guid courseId, Guid campusId, string title, DateTimeOffset dueAt) =>
        StudentPortalFixtures.PublishDigitalHomework(courseId, campusId, title, Published, dueAt);

    /// <summary>A school with two classes, each with its course, and Ali enrolled in the first class only.</summary>
    private static async Task<Setup> SetUpAsync(string name, string domain, ModuleCode[]? modules = null)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, modules ?? [ModuleCode.Lms, ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);

        var enrolledOffering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(enrolledOffering);
        var otherOffering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class2, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(otherOffering);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var enrolledCourse = Course.Create(school.Id, enrolledOffering.Id, "Math", teacher.Id, campusId);
        await TestApp.AddAsync(enrolledCourse);
        var otherCourse = Course.Create(school.Id, otherOffering.Id, "English", teacher.Id, campusId);
        await TestApp.AddAsync(otherCourse);

        var submitterId = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);

        var ali = await StudentPortalFixtures.AdmitAndEnrolAsync("Ali", enrolledOffering.PublicId);
        var accounts = new Dictionary<Guid, string>
        {
            [ali] = await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, domain, "ali", ali),
        };

        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);
        return new Setup(school, enrolledCourse.PublicId, otherCourse.PublicId, await StudentPortalFixtures.CampusPublicIdAsync(school.Id), ali, submitterId, accounts, enrolledOffering.PublicId);
    }
}
