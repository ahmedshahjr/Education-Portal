using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Commands.CreateFeeHead;
using EducationPortal.Application.Fees.Commands.UpdateFeeHead;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeHeads;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>A school's fee heads (Fees module, EDP-39).</summary>
[Route("api/FeeHeads")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class FeeHeadsController(
    IRequestRules rules,
    GetFeeHeadsQueryHandler getFeeHeads,
    CreateFeeHeadCommandHandler createFeeHead,
    UpdateFeeHeadCommandHandler updateFeeHead) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the fee heads")]
    [EndpointDescription("Returns the school's fee heads, active and inactive. Needs the Fees module with the View right.")]
    public async Task<ActionResult<IReadOnlyList<FeeHeadDto>>> GetFeeHeads(CancellationToken cancellationToken)
    {
        var query = new GetFeeHeadsQuery();
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getFeeHeads.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Add a fee head")]
    [EndpointDescription("Adds a fee head with its tax classification. Needs the Fees module with the Create right.")]
    public async Task<ActionResult<Guid>> CreateFeeHead(CreateFeeHeadCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await createFeeHead.Handle(command, cancellationToken));
    }

    [HttpPut("{id:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Change a fee head")]
    [EndpointDescription("Changes the name and tax classification of a fee head, or deactivates it. Needs the Fees module with the Edit right.")]
    public async Task<IActionResult> UpdateFeeHead(Guid id, UpdateFeeHeadCommand command, CancellationToken cancellationToken)
    {
        // The route names the fee head; an id in the body is ignored.
        var request = command with { FeeHeadId = id };
        await rules.CheckAsync(request, cancellationToken);
        await updateFeeHead.Handle(request, cancellationToken);
        return NoContent();
    }
}
