using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Homework.Commands.PublishAssignment;
using EducationPortal.Application.Homework.Common;
using EducationPortal.Application.Homework.Queries.GetAssignments;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Homework and graded assignments published to a course (EDP-61).</summary>
[Route("api/Assignments")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class AssignmentsController(
    IRequestRules rules,
    PublishAssignmentCommandHandler publishAssignment,
    GetAssignmentsQueryHandler getAssignments) : ApiControllerBase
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
}
