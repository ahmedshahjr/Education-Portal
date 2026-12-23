using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Communication.Commands.SendBroadcast;
using EducationPortal.Application.Communication.Queries.GetBroadcastRecipientCount;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>School broadcasts to an audience, sent by email through the outbox (T-011.1).</summary>
[Route("api/Broadcasts")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class BroadcastsController(IRequestRules rules, SendBroadcastCommandHandler sendBroadcast, GetBroadcastRecipientCountQueryHandler recipientCount) : ApiControllerBase
{
    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Send a broadcast")]
    [EndpointDescription("Queues an email to every account the audience reaches and returns how many were queued. Needs the Parent communication module and the Create right.")]
    public async Task<ActionResult<int>> SendBroadcast(SendBroadcastCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await sendBroadcast.Handle(command, cancellationToken));
    }

    [HttpGet("recipient-count")]
    [EndpointSummary("Count the recipients of a broadcast")]
    [EndpointDescription("Returns how many accounts a broadcast to the audience would reach, without queuing anything. Needs the Parent communication module and the Create right.")]
    public async Task<ActionResult<int>> RecipientCount([FromQuery] EventAudience audience, CancellationToken cancellationToken)
    {
        var query = new GetBroadcastRecipientCountQuery { Audience = audience };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await recipientCount.Handle(query, cancellationToken));
    }
}
