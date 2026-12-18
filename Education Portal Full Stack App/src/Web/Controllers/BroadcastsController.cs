using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Communication.Commands.SendBroadcast;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>School broadcasts to an audience, sent by email through the outbox (T-011.1).</summary>
[Route("api/Broadcasts")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class BroadcastsController(IRequestRules rules, SendBroadcastCommandHandler sendBroadcast) : ApiControllerBase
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
}
