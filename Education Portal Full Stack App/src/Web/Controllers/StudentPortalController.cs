using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentPortal.Common;
using EducationPortal.Application.StudentPortal.Commands.SubmitMyHomework;
using EducationPortal.Application.StudentPortal.Commands.UploadMyHomeworkFile;
using EducationPortal.Application.StudentPortal.Queries.GetMyHomeworkFile;
using EducationPortal.Application.StudentPortal.Queries.GetMyHomeworkWorksheet;
using EducationPortal.Application.StudentPortal.Queries.GetMyHomeworkWorksheets;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Application.StudentPortal.Queries.GetMyAttendanceMonth;
using EducationPortal.Application.StudentPortal.Queries.GetMyAttendanceSummary;
using EducationPortal.Application.StudentPortal.Queries.GetMyAchievements;
using EducationPortal.Application.StudentPortal.Queries.GetMyClubs;
using EducationPortal.Application.StudentPortal.Commands.RequestClubJoin;
using EducationPortal.Application.StudentPortal.Queries.GetAvailableClubs;
using EducationPortal.Application.StudentPortal.Queries.GetMyHomework;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResultPdf;
using EducationPortal.Application.StudentPortal.Queries.GetMyPublishedResults;
using EducationPortal.Application.StudentPortal.Queries.GetMyStudentDay;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The student's own view of the school portal (EDP-64). Read only; a student sees only their own records.</summary>
[Route("api/StudentPortal")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class StudentPortalController(
    IRequestRules rules,
    GetMyPublishedResultsQueryHandler getMyPublishedResults,
    GetMyPublishedResultPdfQueryHandler getMyPublishedResultPdf,
    GetMyStudentDayQueryHandler getMyStudentDay,
    GetMyAttendanceSummaryQueryHandler getMyAttendanceSummary,
    GetMyAttendanceMonthQueryHandler getMyAttendanceMonth,
    GetMyHomeworkQueryHandler getMyHomework,
    GetMyClubsQueryHandler getMyClubs,
    GetAvailableClubsQueryHandler getAvailableClubs,
    RequestClubJoinCommandHandler requestClubJoin,
    GetMyAchievementsQueryHandler getMyAchievements,
    SubmitMyHomeworkCommandHandler submitMyHomework,
    UploadMyHomeworkFileCommandHandler uploadMyHomeworkFile,
    GetMyHomeworkFileQueryHandler getMyHomeworkFile,
    GetMyHomeworkFilesQueryHandler getMyHomeworkFiles,
    GetMyHomeworkWorksheetsQueryHandler getMyHomeworkWorksheets,
    GetMyHomeworkWorksheetQueryHandler getMyHomeworkWorksheet) : ApiControllerBase
{
    [HttpGet("me/results")]
    [EndpointSummary("List my published results")]
    [EndpointDescription("Returns the signed-in student's approved marks in published exam terms, per term with total, percentage and the publish date. Optional filters: subject and exam term. Needs the Exams module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MyTermResultDto>>> GetMyPublishedResults(
        [FromQuery] string? subject,
        [FromQuery] Guid? examTermId,
        CancellationToken cancellationToken)
    {
        var query = new GetMyPublishedResultsQuery { Subject = subject, ExamTermId = examTermId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyPublishedResults.Handle(query, cancellationToken));
    }

    [HttpGet("me/results/{examTermId:guid}/pdf")]
    [Produces("application/pdf")]
    [EndpointSummary("Download my report card as PDF")]
    [EndpointDescription("Returns one of the signed-in student's approved, published exam terms as a report card PDF. A term that is not published, or an account that is not a student's, is not found. Needs the Exams module and the View right.")]
    public async Task<IActionResult> GetMyPublishedResultPdf(Guid examTermId, CancellationToken cancellationToken)
    {
        var query = new GetMyPublishedResultPdfQuery { ExamTermId = examTermId };
        await rules.CheckAsync(query, cancellationToken);
        var (content, fileName) = await getMyPublishedResultPdf.Handle(query, cancellationToken);
        return File(content, "application/pdf", fileName);
    }

    [HttpGet("my-day")]
    [EndpointSummary("My student day")]
    [EndpointDescription("Returns the signed-in student's lessons for one day, defaulting to today, for the classes the student is enrolled in. Read only. Needs the Timetable module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<StudentLessonDto>>> GetMyStudentDay(DateOnly? date, CancellationToken cancellationToken)
    {
        var query = new GetMyStudentDayQuery { Date = date };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyStudentDay.Handle(query, cancellationToken));
    }

    [HttpGet("me/attendance")]
    [EndpointSummary("My attendance per course")]
    [EndpointDescription("Returns the signed-in student's attendance counts and percentage for each course, from the saved daily registers. Read only. Needs the Attendance module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MySectionAttendanceDto>>> GetMyAttendance(CancellationToken cancellationToken)
    {
        var query = new GetMyAttendanceSummaryQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyAttendanceSummary.Handle(query, cancellationToken));
    }

    [HttpGet("me/attendance/month")]
    [EndpointSummary("My attendance for a month")]
    [EndpointDescription("Returns the signed-in student's attendance for one calendar month: one row per day and course from the saved daily registers, and the month's percentage. Read only. Needs the Attendance module and the View right.")]
    public async Task<ActionResult<MyAttendanceMonthDto>> GetMyAttendanceMonth(int year, int month, CancellationToken cancellationToken)
    {
        var query = new GetMyAttendanceMonthQuery { Year = year, Month = month };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyAttendanceMonth.Handle(query, cancellationToken));
    }

    [HttpGet("me/homework")]
    [EndpointSummary("My homework")]
    [EndpointDescription("Returns the homework published to the classes the signed-in student is enrolled in, soonest due first. Read only. Needs the LMS module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MyHomeworkDto>>> GetMyHomework(CancellationToken cancellationToken)
    {
        var query = new GetMyHomeworkQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyHomework.Handle(query, cancellationToken));
    }

    [HttpGet("me/clubs")]
    [EndpointSummary("My clubs")]
    [EndpointDescription("Returns the clubs the signed-in student is a member of, by name. Read only. Needs the Clubs module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MyClubDto>>> GetMyClubs(CancellationToken cancellationToken)
    {
        var query = new GetMyClubsQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyClubs.Handle(query, cancellationToken));
    }

    [HttpGet("me/available-clubs")]
    [EndpointSummary("Clubs I can join")]
    [EndpointDescription("Returns the active clubs on the student's campuses the student does not belong to yet, with whether a request is pending. Read only. Needs the Clubs module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<AvailableClubDto>>> GetAvailableClubs(CancellationToken cancellationToken)
    {
        var query = new GetAvailableClubsQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getAvailableClubs.Handle(query, cancellationToken));
    }

    [HttpPost("me/clubs/{id:guid}/join-requests")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Ask to join a club")]
    [EndpointDescription("Records the signed-in student's request to join a club. Needs the Clubs module and the View right.")]
    public async Task<IActionResult> RequestClubJoin(Guid id, CancellationToken cancellationToken)
    {
        var command = new RequestClubJoinCommand { ClubId = id };
        await rules.CheckAsync(command, cancellationToken);
        await requestClubJoin.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("me/achievements")]
    [EndpointSummary("My achievements")]
    [EndpointDescription("Returns the achievements the signed-in student has been awarded, most recent first. Read only. Needs the Clubs module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<MyAchievementDto>>> GetMyAchievements(CancellationToken cancellationToken)
    {
        var query = new GetMyAchievementsQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyAchievements.Handle(query, cancellationToken));
    }

    [HttpPost("me/homework/{assignmentId:guid}/submit")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Mark my homework as handed in")]
    [EndpointDescription("Records that the signed-in student has handed in one of their class's assignments. Marking it again keeps the first time. Needs the LMS module and the View right.")]
    public async Task<IActionResult> SubmitMyHomework(Guid assignmentId, CancellationToken cancellationToken)
    {
        var command = new SubmitMyHomeworkCommand { AssignmentId = assignmentId };
        await rules.CheckAsync(command, cancellationToken);
        await submitMyHomework.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("me/homework/{assignmentId:guid}/file")]
    [RequestSizeLimit(HomeworkFileRules.MaxBytes + 64 * 1024)]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Upload my homework file")]
    [EndpointDescription("Stores the signed-in student's PDF, PNG, JPEG or WebP of at most 10 MB for one of their class's homework, after a malware scan. A homework takes at most three files. Needs the LMS module and the View right.")]
    public async Task<IActionResult> UploadMyHomeworkFile(Guid assignmentId, [FromForm] HomeworkFileForm form, CancellationToken cancellationToken)
    {
        if (form.File is null)
        {
            return BadRequest();
        }

        // Read at most one byte past the limit, so an oversized file is refused without being held in memory.
        await using var stream = form.File.OpenReadStream();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, HomeworkFileRules.MaxBytes + 1, cancellationToken);

        var command = new UploadMyHomeworkFileCommand
        {
            AssignmentId = assignmentId,
            FileName = form.File.FileName,
            Content = buffer.ToArray(),
        };
        await rules.CheckAsync(command, cancellationToken);
        await uploadMyHomeworkFile.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("me/homework/{assignmentId:guid}/files")]
    [EndpointSummary("List my homework files")]
    [EndpointDescription("Lists the files the signed-in student uploaded for one homework, oldest first. Needs the LMS module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<HomeworkFileInfoDto>>> GetMyHomeworkFiles(Guid assignmentId, CancellationToken cancellationToken)
    {
        var query = new GetMyHomeworkFilesQuery { AssignmentId = assignmentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyHomeworkFiles.Handle(query, cancellationToken));
    }

    [HttpGet("me/homework/{assignmentId:guid}/files/{fileId:guid}")]
    [EndpointSummary("Download one of my homework files")]
    [EndpointDescription("Returns one of the signed-in student's own uploaded files for a homework, as an attachment. Needs the LMS module and the View right.")]
    public async Task<IActionResult> GetMyHomeworkFile(Guid assignmentId, Guid fileId, CancellationToken cancellationToken)
    {
        var query = new GetMyHomeworkFileQuery { AssignmentId = assignmentId, FileId = fileId };
        await rules.CheckAsync(query, cancellationToken);
        var file = await getMyHomeworkFile.Handle(query, cancellationToken);
        return HomeworkFileResult(file);
    }

    [HttpGet("me/homework/{assignmentId:guid}/worksheets")]
    [EndpointSummary("List the worksheets of one of my homework")]
    [EndpointDescription("Lists the worksheets the teacher attached to a homework of the signed-in student's own class. Needs the LMS module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<HomeworkFileInfoDto>>> GetMyHomeworkWorksheets(Guid assignmentId, CancellationToken cancellationToken)
    {
        var query = new GetMyHomeworkWorksheetsQuery { AssignmentId = assignmentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyHomeworkWorksheets.Handle(query, cancellationToken));
    }

    [HttpGet("me/homework/{assignmentId:guid}/worksheets/{worksheetId:guid}")]
    [EndpointSummary("Download a worksheet of my homework")]
    [EndpointDescription("Returns one worksheet a teacher attached to a homework of the signed-in student's own class, as an attachment. Needs the LMS module and the View right.")]
    public async Task<IActionResult> GetMyHomeworkWorksheet(Guid assignmentId, Guid worksheetId, CancellationToken cancellationToken)
    {
        var query = new GetMyHomeworkWorksheetQuery { AssignmentId = assignmentId, WorksheetId = worksheetId };
        await rules.CheckAsync(query, cancellationToken);
        var file = await getMyHomeworkWorksheet.Handle(query, cancellationToken);
        return HomeworkFileResult(file);
    }

    private FileContentResult HomeworkFileResult(HomeworkFileDto file)
    {
        // Always an attachment, never inline: a browser must not render a student's file as a page (EDP-61, SEC-WEB).
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "no-store";
        return File(file.Content, file.ContentType, file.FileName);
    }
}
