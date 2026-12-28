using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentLeaves.Commands.DecideHomeroomLeave;
using EducationPortal.Application.StudentLeaves.Commands.DecideStudentLeave;
using EducationPortal.Application.StudentLeaves.Queries.GetHomeroomLeaveRequests;
using EducationPortal.Application.StudentLeaves.Queries.GetStudentLeaveRequests;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

[Route("api/StudentLeaveRequests")]
public class StudentLeaveRequestsController(
    IRequestRules rules,
    GetStudentLeaveRequestsQueryHandler getLeaveRequests,
    DecideStudentLeaveCommandHandler decideLeaveRequest,
    GetHomeroomLeaveRequestsQueryHandler getHomeroomLeaveRequests,
    DecideHomeroomLeaveCommandHandler decideHomeroomLeave) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the student leave requests of my campuses")]
    [EndpointDescription("Returns the student leave requests of the campuses the signed-in staff member is assigned to (every campus for an administrator), newest first, optionally only one status. Needs the Parent communication module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<StudentLeaveRequestDto>>> GetStudentLeaveRequests(LeaveStatus? status, CancellationToken cancellationToken)
    {
        var query = new GetStudentLeaveRequestsQuery { Status = status };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getLeaveRequests.Handle(query, cancellationToken));
    }

    [HttpPost("{id:guid}/decision")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Approve or reject a pending student leave request")]
    [EndpointDescription("A staff member approves or rejects a pending student leave request once. The decision is recorded with the staff member and the time. Needs the Parent communication module and the Approve right on the request's campus.")]
    public async Task<IActionResult> DecideStudentLeaveRequest(Guid id, DecideStudentLeaveCommand command, CancellationToken cancellationToken)
    {
        var request = command with { LeaveId = id };
        await rules.CheckAsync(request, cancellationToken);
        await decideLeaveRequest.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("homeroom")]
    [EndpointSummary("List the leave requests of my homeroom students")]
    [EndpointDescription("Returns the student leave requests of the students on the rosters of the sections the signed-in teacher is the homeroom teacher of, newest first. Needs the Attendance module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<StudentLeaveRequestDto>>> GetHomeroomLeaveRequests(CancellationToken cancellationToken)
    {
        var query = new GetHomeroomLeaveRequestsQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getHomeroomLeaveRequests.Handle(query, cancellationToken));
    }

    [HttpPost("{id:guid}/homeroom-decision")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Approve or reject a leave request of my homeroom student")]
    [EndpointDescription("A homeroom teacher approves or rejects a pending leave request of a student on the roster of their own homeroom section, once. Needs the Attendance module and the Edit right. Anyone else is refused.")]
    public async Task<IActionResult> DecideHomeroomLeaveRequest(Guid id, DecideHomeroomLeaveCommand command, CancellationToken cancellationToken)
    {
        var request = command with { LeaveId = id };
        await rules.CheckAsync(request, cancellationToken);
        await decideHomeroomLeave.Handle(request, cancellationToken);
        return NoContent();
    }
}
