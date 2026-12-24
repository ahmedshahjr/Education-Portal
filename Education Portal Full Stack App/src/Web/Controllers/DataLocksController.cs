using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Commands.BulkSetPeriodCutoff;
using EducationPortal.Application.DataLocks.Commands.GrantPeriodUnlock;
using EducationPortal.Application.DataLocks.Commands.RelockPeriod;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.DataLocks.Queries.GetPeriodLockHistory;
using EducationPortal.Application.DataLocks.Queries.GetPeriodLocks;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Period data locks per campus (EDP-6). The master tenant names the school with <c>schoolId</c>.</summary>
[Route("api/DataLocks")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class DataLocksController(
    IRequestRules rules,
    GetPeriodLocksQueryHandler getLocks,
    GetPeriodLockHistoryQueryHandler getHistory,
    SetPeriodCutoffCommandHandler setCutoff,
    BulkSetPeriodCutoffCommandHandler bulkSetCutoff,
    GrantPeriodUnlockCommandHandler grantUnlock,
    RelockPeriodCommandHandler relock) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the period locks of a campus")]
    [EndpointDescription("Returns every section of the campus with its cutoff date and any active temporary unlock. Needs the Period data locks module.")]
    public async Task<ActionResult<IReadOnlyList<PeriodLockDto>>> GetLocks(Guid? schoolId, Guid campusId, CancellationToken cancellationToken)
    {
        var query = new GetPeriodLocksQuery { SchoolId = schoolId, CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getLocks.Handle(query, cancellationToken));
    }

    [HttpGet("history")]
    [EndpointSummary("List the period lock history of a campus")]
    [EndpointDescription("Returns cutoff changes, temporary unlocks and relocks, newest first. Read only.")]
    public async Task<ActionResult<IReadOnlyList<PeriodLockChangeDto>>> GetHistory(Guid? schoolId, Guid campusId, DataLockSection? section, CancellationToken cancellationToken)
    {
        var query = new GetPeriodLockHistoryQuery { SchoolId = schoolId, CampusId = campusId, Section = section };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getHistory.Handle(query, cancellationToken));
    }

    [HttpPut("cutoff")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Set or advance a section's cutoff date")]
    [EndpointDescription("Sets the last closed day of a section on a campus. Not in the future. A backward move needs a reason.")]
    public async Task<IActionResult> SetCutoff(Guid? schoolId, SetPeriodCutoffCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        await setCutoff.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPut("cutoff/group")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Set the cutoff of a whole module group")]
    [EndpointDescription("Sets the same last closed day on every section of a module group on a campus, for example all fees sections. Not in the future. A backward move needs a reason. Returns how many sections changed.")]
    public async Task<ActionResult<int>> SetGroupCutoff(Guid? schoolId, BulkSetPeriodCutoffCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await bulkSetCutoff.Handle(request, cancellationToken));
    }

    [HttpPost("unlock")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Grant a temporary unlock")]
    [EndpointDescription("Opens a closed section for writes for 1 to 72 hours (24 by default). Needs a reason and the Approve right.")]
    public async Task<ActionResult<DateTimeOffset>> GrantUnlock(Guid? schoolId, GrantPeriodUnlockCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await grantUnlock.Handle(request, cancellationToken));
    }

    [HttpPost("relock")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("End a temporary unlock")]
    [EndpointDescription("Ends an active temporary unlock now. Needs the Approve right.")]
    public async Task<ActionResult<bool>> Relock(Guid? schoolId, RelockPeriodCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await relock.Handle(request, cancellationToken));
    }
}
