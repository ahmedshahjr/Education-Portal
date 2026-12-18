using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Commands.DecideFeeConcession;
using EducationPortal.Application.Fees.Commands.ProposeFeeConcession;
using EducationPortal.Application.Fees.Commands.RevokeFeeConcession;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeConcessions;
using EducationPortal.Application.Fees.Queries.GetSiblingRank;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Fee concessions, scholarships and the sibling rank of a student (Fees module, EDP-40).</summary>
[Route("api/FeeConcessions")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class FeeConcessionsController(
    IRequestRules rules,
    GetFeeConcessionsQueryHandler getConcessions,
    ProposeFeeConcessionCommandHandler proposeConcession,
    DecideFeeConcessionCommandHandler decideConcession,
    RevokeFeeConcessionCommandHandler revokeConcession,
    GetSiblingRankQueryHandler getSiblingRank) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List concessions")]
    [EndpointDescription("Returns the concessions of the campuses the user may see, filtered by campus, status and kind. Needs the Fees module with the View right.")]
    public async Task<ActionResult<IReadOnlyList<FeeConcessionDto>>> GetFeeConcessions([FromQuery] GetFeeConcessionsQuery query, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getConcessions.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Propose a concession")]
    [EndpointDescription("Proposes a discount or waiver for a student; it stays pending until another approver decides it. Needs the Fees module with the Create right on the campus.")]
    public async Task<ActionResult<Guid>> ProposeFeeConcession(ProposeFeeConcessionCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await proposeConcession.Handle(command, cancellationToken));
    }

    [HttpPost("{id:guid}/decision")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Approve or reject a concession")]
    [EndpointDescription("Approves or rejects a pending concession with a reason. The proposer cannot decide it. Needs the Fees module with the Approve right on the campus.")]
    public async Task<IActionResult> DecideFeeConcession(Guid id, DecideFeeConcessionCommand command, CancellationToken cancellationToken)
    {
        var request = command with { ConcessionId = id };
        await rules.CheckAsync(request, cancellationToken);
        await decideConcession.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/revoke")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Revoke an approved concession")]
    [EndpointDescription("Ends an approved concession from an effective date, with a reason. Past invoices stay unchanged. Needs the Fees module with the Approve right on the campus.")]
    public async Task<IActionResult> RevokeFeeConcession(Guid id, RevokeFeeConcessionCommand command, CancellationToken cancellationToken)
    {
        var request = command with { ConcessionId = id };
        await rules.CheckAsync(request, cancellationToken);
        await revokeConcession.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("siblings/{studentId:guid}")]
    [EndpointSummary("Get a student's sibling rank")]
    [EndpointDescription("Returns the student's rank among the active students of its household and the household size. Needs the Fees module with the View right.")]
    public async Task<ActionResult<SiblingRankDto>> GetSiblingRank(Guid studentId, CancellationToken cancellationToken)
    {
        var query = new GetSiblingRankQuery { StudentId = studentId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getSiblingRank.Handle(query, cancellationToken));
    }
}
