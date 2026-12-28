using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Commands.ApplyLeave;
using EducationPortal.Application.HrPayroll.Commands.CancelLeave;
using EducationPortal.Application.HrPayroll.Commands.DecideLeave;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Commands.SetLeaveAllowance;
using EducationPortal.Application.HrPayroll.Commands.SubmitMyLeave;
using EducationPortal.Application.HrPayroll.Queries.GetLeaveApplicationDetail;
using EducationPortal.Application.HrPayroll.Queries.GetLeaveApplications;
using EducationPortal.Application.HrPayroll.Queries.GetLeaveBalance;
using EducationPortal.Application.HrPayroll.Queries.GetMyLeaveApplications;
using EducationPortal.Application.HrPayroll.Queries.GetMyLeaveBalance;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

[Route("api/Leave")]
public class LeaveController(
    IRequestRules rules,
    GetLeaveApplicationsQueryHandler getLeave,
    ApplyLeaveCommandHandler applyLeave,
    DecideLeaveCommandHandler decideLeave,
    CancelLeaveCommandHandler cancelLeave,
    GetLeaveApplicationDetailQueryHandler getDetail,
    GetLeaveBalanceQueryHandler getBalance,
    GetMyLeaveBalanceQueryHandler getMyBalance,
    GetMyLeaveApplicationsQueryHandler getMyApplications,
    SetLeaveAllowanceCommandHandler setAllowance,
    SubmitMyLeaveCommandHandler submitMyLeave) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the leave applications of a campus")]
    [EndpointDescription("Returns the leave applications of one campus, newest first, optionally filtered by status, leave type, track and the dates the leave overlaps. Needs the HR and payroll module.")]
    public async Task<ActionResult<IReadOnlyList<LeaveApplicationDto>>> GetLeave(Guid? schoolId, Guid campusId, LeaveStatus? status, LeaveType? type, StaffTrack? track, DateTime? from, DateTime? to, CancellationToken cancellationToken)
    {
        // The generated client sends ISO date-times; the calendar day of each is used.
        var query = new GetLeaveApplicationsQuery { SchoolId = schoolId, CampusId = campusId, Status = status, Type = type, Track = track, From = from is { } f ? DateOnly.FromDateTime(f) : null, To = to is { } t ? DateOnly.FromDateTime(t) : null };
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

    [HttpGet("{id:guid}")]
    [EndpointSummary("Read one leave application with its day breakdown")]
    [EndpointDescription("Returns the leave with how its calendar days split into weekend, holiday and sandwiched days, and its decision and cancellation reasons. Needs the View right on HR and payroll.")]
    public async Task<ActionResult<LeaveApplicationDetailDto>> GetLeaveDetail(Guid id, Guid? schoolId, CancellationToken cancellationToken)
    {
        var query = new GetLeaveApplicationDetailQuery { SchoolId = schoolId, LeaveId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getDetail.Handle(query, cancellationToken));
    }

    [HttpPost("{id:guid}/cancel")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Cancel an approved leave with a reason")]
    [EndpointDescription("Cancels an approved leave; the reason is required. Needs the Approve right on HR and payroll for the leave's campus, and the leave's days must be open in the data lock.")]
    public async Task<IActionResult> CancelLeave(Guid id, Guid? schoolId, CancelLeaveCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, LeaveId = id };
        await rules.CheckAsync(request, cancellationToken);
        await cancelLeave.Handle(request, cancellationToken);
        return NoContent();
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

    [HttpGet("balance")]
    [EndpointSummary("Read the leave balance of a staff member")]
    [EndpointDescription("Returns, for each leave type, the year's allowance, the approved days used and the days left. Needs the View right on HR and payroll.")]
    public async Task<ActionResult<IReadOnlyList<LeaveBalanceDto>>> GetBalance(Guid? schoolId, Guid staffId, Guid campusId, int year, CancellationToken cancellationToken)
    {
        var query = new GetLeaveBalanceQuery { SchoolId = schoolId, StaffId = staffId, CampusId = campusId, Year = year };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getBalance.Handle(query, cancellationToken));
    }

    [HttpPost("my-applications")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Request leave for the signed-in staff member")]
    [EndpointDescription("Records a pending leave request for the person on the signed-in account, on their own campus. The HR office decides it. Needs only the HR and payroll module.")]
    public async Task<ActionResult<Guid>> SubmitMyLeave(SubmitMyLeaveCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await submitMyLeave.Handle(command, cancellationToken));
    }

    [HttpPut("allowance")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Set the leave allowance of a staff member")]
    [EndpointDescription("Sets how many days of one leave type a staff member may take in a year. Needs the Edit right on HR and payroll.")]
    public async Task<ActionResult<Guid>> SetLeaveAllowance(Guid? schoolId, SetLeaveAllowanceCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await setAllowance.Handle(request, cancellationToken));
    }

    [HttpGet("my-balance")]
    [EndpointSummary("Read my own leave balance")]
    [EndpointDescription("Returns the signed-in person's leave balance for each leave type in a year. The staff member is the person on the signed-in account, so no one can read another person's balance. Needs the HR and payroll module.")]
    public async Task<ActionResult<IReadOnlyList<LeaveBalanceDto>>> GetMyBalance(int year, CancellationToken cancellationToken)
    {
        var query = new GetMyLeaveBalanceQuery { Year = year };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyBalance.Handle(query, cancellationToken));
    }

    [HttpGet("my-applications")]
    [EndpointSummary("Read my own leave applications")]
    [EndpointDescription("Returns the signed-in person's own leave applications, newest first. Needs the HR and payroll module.")]
    public async Task<ActionResult<IReadOnlyList<LeaveApplicationDto>>> GetMyApplications(CancellationToken cancellationToken)
    {
        var query = new GetMyLeaveApplicationsQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getMyApplications.Handle(query, cancellationToken));
    }
}
