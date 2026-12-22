using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Sync.Commands.ApplySyncBatch;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Campus-to-cloud sync of offline work (Fees module, EDP-69).</summary>
[Route("api/Sync")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class SyncController(IRequestRules rules, ApplySyncBatchCommandHandler applySyncBatch) : ApiControllerBase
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
}
