using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Commands.GradeAssignment;
using EducationPortal.Application.Homework.Commands.PublishAssignment;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Homework.Queries.GetAssignments;
using EducationPortal.Application.Homework.Queries.GetAssignmentSubmissions;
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
    GradeAssignmentCommandHandler gradeAssignment,
    GetAssignmentSubmissionsQueryHandler getAssignmentSubmissions) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the assignments of a course")]
    [EndpointDescription("Lists the assignments published to a course, newest first, for the campuses the user is assigned to. Needs the LMS module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<AssignmentDto>>> GetAssignments(Guid courseId, CancellationToken cancellationToken)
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
}
