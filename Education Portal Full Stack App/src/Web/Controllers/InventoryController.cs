using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Inventory.Commands.FinishAssetMaintenance;
using EducationPortal.Application.Inventory.Commands.IssueAssetCustody;
using EducationPortal.Application.Inventory.Commands.RegisterInventoryUnit;
using EducationPortal.Application.Inventory.Commands.RetireInventoryUnit;
using EducationPortal.Application.Inventory.Commands.ReturnAssetCustody;
using EducationPortal.Application.Inventory.Commands.WriteOffIssuedInventoryUnit;
using EducationPortal.Application.Inventory.Queries.GetActiveAssetCustody;
using EducationPortal.Application.Inventory.Queries.GetAssetCustodyHistory;
using EducationPortal.Application.Inventory.Common;
using EducationPortal.Application.Inventory.Queries.GetInventoryUnit;
using EducationPortal.Application.Inventory.Queries.GetInventoryUnits;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The serialized assets of a school and their custody (EDP-68, Inventory module). Each action checks the module and rights first.</summary>
[Route("api/Inventory")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class InventoryController(
    IRequestRules rules,
    GetInventoryUnitsQueryHandler getUnits,
    GetAssetCustodyHistoryQueryHandler getHistory,
    GetActiveAssetCustodyQueryHandler getActiveCustody,
    RegisterInventoryUnitCommandHandler register,
    IssueAssetCustodyCommandHandler issue,
    ReturnAssetCustodyCommandHandler returnAsset,
    FinishAssetMaintenanceCommandHandler finishMaintenance,
    RetireInventoryUnitCommandHandler retire,
    WriteOffIssuedInventoryUnitCommandHandler writeOffIssued,
    GetInventoryUnitQueryHandler getUnit) : ApiControllerBase
{
    [HttpGet("units")]
    [EndpointSummary("List the serialized assets")]
    [EndpointDescription("Returns the school's assets on the campuses the user may view, with the current holder of each issued one. Optional campus and status. Needs the Inventory module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<InventoryUnitDto>>> GetUnits([FromQuery] Guid? campusId, [FromQuery] InventoryStatus? status, CancellationToken cancellationToken)
    {
        var query = new GetInventoryUnitsQuery { CampusId = campusId, Status = status };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getUnits.Handle(query, cancellationToken));
    }

    [HttpGet("units/{id:guid}")]
    [EndpointSummary("Get a serialized asset")]
    [EndpointDescription("Returns one asset with its current holder. Needs the Inventory module and the View right on the asset's campus.")]
    public async Task<ActionResult<InventoryUnitDto>> GetUnit(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetInventoryUnitQuery { UnitId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getUnit.Handle(query, cancellationToken));
    }

    [HttpGet("custody")]
    [EndpointSummary("The assets staff hold now")]
    [EndpointDescription("Returns every open custody period on the campuses the user may view: the holder, the asset, the hand-over date, the days held and whether the holder's open exit clearance is blocked by it. Optional campus. Needs the Inventory module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<ActiveAssetCustodyDto>>> GetActiveCustody([FromQuery] Guid? campusId, CancellationToken cancellationToken)
    {
        var query = new GetActiveAssetCustodyQuery { CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getActiveCustody.Handle(query, cancellationToken));
    }

    [HttpGet("units/{id:guid}/custody")]
    [EndpointSummary("The custody history of an asset")]
    [EndpointDescription("Returns every custody period of the asset, newest first, with the holder, the dates and the conditions. Needs the Inventory module and the View right on the asset's campus.")]
    public async Task<ActionResult<IReadOnlyList<AssetCustodyPeriodDto>>> GetCustodyHistory(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetAssetCustodyHistoryQuery { UnitId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getHistory.Handle(query, cancellationToken));
    }

    [HttpPost("units")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Register a serialized asset")]
    [EndpointDescription("Adds an asset with its serial number (unique per campus), name and category. Needs the Inventory module and the Create right on the campus.")]
    public async Task<ActionResult<Guid>> Register(RegisterInventoryUnitCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await register.Handle(command, cancellationToken));
    }

    [HttpPost("units/{id:guid}/custody")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Issue an asset to a staff member")]
    [EndpointDescription("Hands an available asset to one staff member and records the condition. Needs the Inventory module and the Edit right on the campus.")]
    public async Task<IActionResult> Issue(Guid id, IssueAssetCustodyCommand command, CancellationToken cancellationToken)
    {
        // The route names the asset; an id in the body is ignored.
        var request = command with { UnitId = id };
        await rules.CheckAsync(request, cancellationToken);
        await issue.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("units/{id:guid}/return")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Return an issued asset")]
    [EndpointDescription("Closes the custody period, records the return inspection and sends a unit needing repair to maintenance. Needs the Inventory module and the Edit right on the campus.")]
    public async Task<IActionResult> Return(Guid id, ReturnAssetCustodyCommand command, CancellationToken cancellationToken)
    {
        var request = command with { UnitId = id };
        await rules.CheckAsync(request, cancellationToken);
        await returnAsset.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("units/{id:guid}/maintenance-finished")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Mark an asset repaired")]
    [EndpointDescription("Makes an asset in maintenance available again. Needs the Inventory module and the Edit right on the campus.")]
    public async Task<IActionResult> FinishMaintenance(Guid id, CancellationToken cancellationToken)
    {
        var request = new FinishAssetMaintenanceCommand { UnitId = id };
        await rules.CheckAsync(request, cancellationToken);
        await finishMaintenance.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("units/{id:guid}/retire")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Retire an asset")]
    [EndpointDescription("Retires an asset for disposal or write-off. An issued asset must be returned first. Needs the Inventory module and the Approve right on the campus.")]
    public async Task<IActionResult> Retire(Guid id, RetireInventoryUnitCommand command, CancellationToken cancellationToken)
    {
        var request = command with { UnitId = id };
        await rules.CheckAsync(request, cancellationToken);
        await retire.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("units/{id:guid}/write-off")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Write off an asset that is still held")]
    [EndpointDescription("Closes the holder's custody with a reason, takes the asset back and retires it, for an asset lost or damaged beyond repair. Clears the holder's Inventory exit gate. Needs the Inventory module and the Approve right on the campus.")]
    public async Task<IActionResult> WriteOffIssued(Guid id, WriteOffIssuedInventoryUnitCommand command, CancellationToken cancellationToken)
    {
        var request = command with { UnitId = id };
        await rules.CheckAsync(request, cancellationToken);
        await writeOffIssued.Handle(request, cancellationToken);
        return NoContent();
    }
}
