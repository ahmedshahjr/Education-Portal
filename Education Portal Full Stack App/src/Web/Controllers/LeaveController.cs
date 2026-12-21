using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Commands.ApplyLeave;
using EducationPortal.Application.HrPayroll.Commands.DecideLeave;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetLeaveApplications;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

[Route("api/Leave")]
public class LeaveController(
    IRequestRules rules,
    GetLeaveApplicationsQueryHandler getLeave,
    ApplyLeaveCommandHandler applyLeave,
    DecideLeaveCommandHandler decideLeave) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the leave applications of a campus")]
    [EndpointDescription("Returns the leave applications of one campus, newest first, optionally only one status. Needs the HR and payroll module.")]
    public async Task<ActionResult<IReadOnlyList<LeaveApplicationDto>>> GetLeave(Guid? schoolId, Guid campusId, LeaveStatus? status, CancellationToken cancellationToken)
    {
        var query = new GetLeaveApplicationsQuery { SchoolId = schoolId, CampusId = campusId, Status = status };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getLeave.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Apply for leave for a staff member")]
    [EndpointDescription("Records a pending leave application and counts its billable days with the weekend sandwich rule. Needs the Create right on HR and payroll.")]
    public async Task<ActionResult<Guid>> Apply(Guid? schoolId, ApplyLeaveCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await applyLeave.Handle(request, cancellationToken));
    }

    [HttpPost("{id:guid}/decision")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Approve or reject a pending leave application")]
    [EndpointDescription("The Principal approves or rejects a pending leave application once. Needs the Approve right on HR and payroll.")]
    public async Task<IActionResult> Decide(Guid id, Guid? schoolId, DecideLeaveCommand command, CancellationToken cancellationToken)
    {
        var request = command with { LeaveId = id, SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        await decideLeave.Handle(request, cancellationToken);
        return NoContent();
    }
}
