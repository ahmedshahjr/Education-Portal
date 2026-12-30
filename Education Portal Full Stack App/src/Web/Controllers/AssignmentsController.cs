using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Application.Homework.Commands.ArchiveAssignment;
using EducationPortal.Application.Homework.Commands.CloseAssignment;
using EducationPortal.Application.Homework.Commands.GradeAssignment;
using EducationPortal.Application.Homework.Commands.MarkHomeworkCompletion;
using EducationPortal.Application.Homework.Commands.PublishAssignment;
using EducationPortal.Application.Homework.Commands.UpdateAssignment;
using EducationPortal.Application.Homework.Commands.UploadWorksheet;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Homework.Queries.GetAssignments;
using EducationPortal.Application.Homework.Queries.GetMyHomeworkQueue;
using EducationPortal.Application.Homework.Queries.GetAssignmentSubmissions;
using EducationPortal.Application.Homework.Queries.GetAssignmentWorksheets;
using EducationPortal.Application.Homework.Queries.GetSubmissionFile;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Homework and graded assignments published to a course (EDP-61).</summary>
[Route("api/Assignments")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class AssignmentsController(
    IRequestRules rules,
    PublishAssignmentCommandHandler publishAssignment,
    GetAssignmentsQueryHandler getAssignments,
    GetMyHomeworkQueueQueryHandler getMyQueue,
    GradeAssignmentCommandHandler gradeAssignment,
    MarkHomeworkCompletionCommandHandler markHomeworkCompletion,
    GetAssignmentSubmissionsQueryHandler getAssignmentSubmissions,
    GetSubmissionFileQueryHandler getSubmissionFile,
    CloseAssignmentCommandHandler closeAssignment,
    ArchiveAssignmentCommandHandler archiveAssignment,
    UpdateAssignmentCommandHandler updateAssignment,
    UploadWorksheetCommandHandler uploadWorksheet,
    GetAssignmentWorksheetsQueryHandler getAssignmentWorksheets) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the assignments")]
    [EndpointDescription("Lists the published assignments, newest first, for the campuses the user is assigned to: those of one course, or without courseId the 200 newest of every course the user teaches or covers (every course for an administrator). Needs the LMS module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<AssignmentDto>>> GetAssignments(Guid? courseId, CancellationToken cancellationToken)
    {
        var query = new GetAssignmentsQuery { CourseId = courseId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getAssignments.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Publish an assignment")]
    [EndpointDescription("Publishes an assignment to a course. Only the course's teacher or an administrator, for a campus the user is assigned to. Needs the LMS module and the Create right.")]
    public async Task<ActionResult<Guid>> PublishAssignment(PublishAssignmentCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await publishAssignment.Handle(command, cancellationToken));
    }

    [HttpGet("{assignmentId:guid}/submissions")]
    [EndpointSummary("List the students of an assignment with their grades")]
    [EndpointDescription("Lists every student in the course's class with the score and feedback recorded for the assignment (empty until graded). Only the course's teacher or an administrator, for a campus the user is assigned to. Needs the LMS module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<AssignmentSubmissionDto>>> GetAssignmentSubmissions(Guid assignmentId, CancellationToken cancellationToken)
    {
        var query = new GetAssignmentSubmissionsQuery { AssignmentId = assignmentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getAssignmentSubmissions.Handle(query, cancellationToken));
    }

    [HttpGet("{assignmentId:guid}/submissions/{studentId:guid}/files/{fileId:guid}")]
    [Produces("application/octet-stream")] // the file's own type is set on the response; this lets the client generator type it as a file
    [EndpointSummary("Download a student's homework file")]
    [EndpointDescription("Returns one file a student handed in for an assignment, as an attachment. Only the course's teacher or an administrator, for a campus the user is assigned to. Needs the LMS module and the View right.")]
    public async Task<IActionResult> GetSubmissionFile(Guid assignmentId, Guid studentId, Guid fileId, CancellationToken cancellationToken)
    {
        var query = new GetSubmissionFileQuery { AssignmentId = assignmentId, StudentId = studentId, FileId = fileId };
        await rules.CheckAsync(query, cancellationToken);
        var file = await getSubmissionFile.Handle(query, cancellationToken);

        // Always an attachment, never inline: a browser must not render a student's file as a page (EDP-61, SEC-WEB).
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "no-store";
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPut("grade")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Grade a student's assignment")]
    [EndpointDescription("Records a student's score and feedback on a scored assignment. Only the course's teacher or an administrator, for a campus the user is assigned to, and only for a student in the course's class. Needs the LMS module and the Edit right.")]
    public async Task<IActionResult> GradeAssignment(GradeAssignmentCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await gradeAssignment.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPut("completion")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Mark a student's homework as Completed, Incomplete or Missing")]
    [EndpointDescription("Records the teacher's verdict on a student's homework. It does not change the score. Only the course's teacher or an administrator, for a campus the user is assigned to, and only for a student in the course's class. Needs the LMS module and the Edit right.")]
    public async Task<IActionResult> MarkHomeworkCompletion(MarkHomeworkCompletionCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await markHomeworkCompletion.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("close")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Close an assignment")]
    [EndpointDescription("Closes an assignment so it takes no more hand-ins. Only the course's teacher or an administrator, for a campus the user is assigned to. Needs the LMS module and the Edit right.")]
    public async Task<IActionResult> CloseAssignment(CloseAssignmentCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await closeAssignment.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("archive")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Archive an assignment")]
    [EndpointDescription("Archives an assignment: it leaves the list but its hand-ins are kept. Only the course's teacher or an administrator, for a campus the user is assigned to. Needs the LMS module and the Edit right.")]
    public async Task<IActionResult> ArchiveAssignment(ArchiveAssignmentCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await archiveAssignment.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("update")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Edit an assignment")]
    [EndpointDescription("Changes an assignment's title, instructions and due time. The due time may not be before the publish time. Only the course's teacher or an administrator, for a campus the user is assigned to. Needs the LMS module and the Edit right.")]
    public async Task<IActionResult> UpdateAssignment(UpdateAssignmentCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        await updateAssignment.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("my-queue")]
    [EndpointSummary("Read my homework queue")]
    [EndpointDescription("Returns the assignments of the signed-in teacher's own courses with submitted, ungraded and total counts, the ungraded ones first. Needs the LMS module.")]
    public async Task<ActionResult<IReadOnlyList<HomeworkQueueItemDto>>> GetMyQueue(CancellationToken cancellationToken)
    {
        var query = new GetMyHomeworkQueueQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyQueue.Handle(query, cancellationToken));
    }

    [HttpGet("{assignmentId:guid}/worksheets")]
    [EndpointSummary("List the worksheets of a homework")]
    [EndpointDescription("Lists the worksheets a teacher attached to a homework. Only the course's teacher or an administrator, for a campus the user is assigned to. Needs the LMS module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<HomeworkFileInfoDto>>> GetWorksheets(Guid assignmentId, CancellationToken cancellationToken)
    {
        var query = new GetAssignmentWorksheetsQuery { AssignmentId = assignmentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getAssignmentWorksheets.Handle(query, cancellationToken));
    }

    [HttpPost("{assignmentId:guid}/worksheets")]
    [RequestSizeLimit(HomeworkFileRules.MaxBytes + 64 * 1024)]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Attach a worksheet to a homework")]
    [EndpointDescription("Stores a PDF, PNG, JPEG or WebP worksheet of at most 10 MB for a homework, after a malware scan. A homework takes at most three worksheets. Only the course's teacher or an administrator. Needs the LMS module and the Edit right.")]
    public async Task<IActionResult> UploadWorksheet(Guid assignmentId, [FromForm] HomeworkFileForm form, CancellationToken cancellationToken)
    {
        if (form.File is null)
        {
            return BadRequest();
        }

        // Read at most one byte past the limit, so an oversized file is refused without being held in memory.
        await using var stream = form.File.OpenReadStream();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, HomeworkFileRules.MaxBytes + 1, cancellationToken);

        var command = new UploadWorksheetCommand
        {
            AssignmentId = assignmentId,
            FileName = form.File.FileName,
            Content = buffer.ToArray(),
        };
        await rules.CheckAsync(command, cancellationToken);
        await uploadWorksheet.Handle(command, cancellationToken);
        return NoContent();
    }
}
