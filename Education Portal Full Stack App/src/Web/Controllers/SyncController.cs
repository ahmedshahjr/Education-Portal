using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Sync.Commands.ApplySyncBatch;
using EducationPortal.Application.Sync.Commands.ResolveSyncConflict;
using EducationPortal.Application.Sync.Queries.GetSyncChanges;
using EducationPortal.Application.Sync.Queries.GetSyncConflicts;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Campus-to-cloud sync of offline work (Fees module, EDP-69) and the conflict inbox of a campus (OfflineSync module, EDP-22).</summary>
[Route("api/Sync")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class SyncController(IRequestRules rules, ApplySyncBatchCommandHandler applySyncBatch, GetSyncConflictsQueryHandler getSyncConflicts, ResolveSyncConflictCommandHandler resolveSyncConflict, GetSyncChangesQueryHandler getSyncChanges) : ApiControllerBase
{
    [HttpPost("batches")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Apply a campus batch of offline payments")]
    [EndpointDescription("Applies the counter payments a campus took offline. Each operation is applied once per client operation id: a repeated operation returns its stored outcome and changes nothing. A payment above the invoice's balance is kept, the excess is credited and a dual-payment conflict is raised. Needs the Fees module with the Create right on each campus of the batch.")]
    public async Task<ActionResult<ApplySyncBatchResult>> ApplySyncBatch(ApplySyncBatchCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await applySyncBatch.Handle(command, cancellationToken));
    }

    [HttpGet("changes")]
    [EndpointSummary("Pull the fee invoice changes of a campus")]
    [EndpointDescription("Returns the fee invoices of a campus changed strictly after the watermark, oldest change first, at most 500, with the balances an offline counter needs. The first pull has no watermark. The response watermark is the time of the last change sent; the device asks again with it. Carries no personal data. Needs the Fees module with the View right on the campus.")]
    public async Task<ActionResult<SyncChangesDto>> GetSyncChanges([FromQuery] GetSyncChangesQuery query, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getSyncChanges.Handle(query, cancellationToken));
    }

    [HttpGet("conflicts")]
    [EndpointSummary("List the sync conflicts of a campus")]
    [EndpointDescription("Lists the dual-payment conflicts a campus raised, newest first, with the invoice and receipt numbers and the excess credited to 2150 Advance fee credit. Needs the OfflineSync module with the View right on the campus. Read only: a resolution is not built yet.")]
    public async Task<ActionResult<IReadOnlyList<SyncConflictDto>>> GetSyncConflicts([FromQuery] GetSyncConflictsQuery query, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getSyncConflicts.Handle(query, cancellationToken));
    }

    [HttpPost("conflicts/{id:guid}/resolution")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Resolve a sync conflict")]
    [EndpointDescription("Closes an open dual-payment conflict of a campus with a resolution and a reason, once. Records the audit event. No receipt, journal entry or balance changes. Needs the OfflineSync module with the Approve right on the campus.")]
    public async Task<IActionResult> ResolveSyncConflict(Guid id, ResolveSyncConflictCommand command, CancellationToken cancellationToken)
    {
        var request = command with { ConflictId = id };
        await rules.CheckAsync(request, cancellationToken);
        await resolveSyncConflict.Handle(request, cancellationToken);
        return NoContent();
    }
}
