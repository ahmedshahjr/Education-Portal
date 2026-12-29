using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Commands.RecordStaffClearance;
using EducationPortal.Application.HrPayroll.Commands.UpdateStaffClearanceStatus;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetStaffClearanceHistory;
using EducationPortal.Application.HrPayroll.Queries.GetStaffClearances;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Staff licences and clearances for gated duties (EDP-53). The master tenant names the school with <c>schoolId</c>.</summary>
[Route("api/StaffClearances")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class StaffClearancesController(
    IRequestRules rules,
    GetStaffClearancesQueryHandler getClearances,
    GetStaffClearanceHistoryQueryHandler getHistory,
    RecordStaffClearanceCommandHandler recordClearance,
    UpdateStaffClearanceStatusCommandHandler updateStatus) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the staff clearances of a campus")]
    [EndpointDescription("Returns each clearance with its standing today: pending, verified, expiring soon, expired or failed. Filters by type and standing. Needs the HR and payroll module.")]
    public async Task<ActionResult<IReadOnlyList<StaffClearanceDto>>> GetClearances(Guid? schoolId, Guid campusId, ClearanceType? type, ClearanceStanding? standing, CancellationToken cancellationToken)
    {
        var query = new GetStaffClearancesQuery { SchoolId = schoolId, CampusId = campusId, Type = type, Standing = standing };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getClearances.Handle(query, cancellationToken));
    }

    [HttpGet("{id:guid}/history")]
    [EndpointSummary("Get a clearance's verification history")]
    [EndpointDescription("Returns each status the clearance has had, newest first, with who set it and when. Needs the HR and payroll module.")]
    public async Task<ActionResult<IReadOnlyList<StaffClearanceHistoryDto>>> GetClearanceHistory(Guid id, Guid? schoolId, CancellationToken cancellationToken)
    {
        var query = new GetStaffClearanceHistoryQuery { SchoolId = schoolId, Id = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getHistory.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Record a staff clearance")]
    [EndpointDescription("Records a clearance of a staff member as pending. One per person and type. Needs the Create right on HR and payroll.")]
    public async Task<ActionResult<Guid>> RecordClearance(Guid? schoolId, RecordStaffClearanceCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await recordClearance.Handle(request, cancellationToken));
    }

    [HttpPut("{id:guid}/status")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Set a clearance's status")]
    [EndpointDescription("Sets pending, verified or failed, with an expiry date after today for a verified clearance. Verifying needs the Approve right as well.")]
    public async Task<IActionResult> UpdateStatus(Guid id, Guid? schoolId, UpdateStaffClearanceStatusCommand command, CancellationToken cancellationToken)
    {
        var request = command with { Id = id, SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        await updateStatus.Handle(request, cancellationToken);
        return NoContent();
    }
}
