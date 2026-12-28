using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Communication.Commands.RetryDelivery;
using EducationPortal.Application.Communication.Queries.GetDeliveryLogs;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The delivery log of outgoing messages, and retrying a dead letter (T-011.1). Append-only: nothing here deletes a row.</summary>
[Route("api/DeliveryLogs")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class DeliveryLogsController(
    IRequestRules rules,
    GetDeliveryLogsQueryHandler getDeliveryLogs,
    RetryDeliveryCommandHandler retryDelivery) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the delivery log")]
    [EndpointDescription("Returns the newest outgoing messages of the school, optionally for one status, one channel, one campus and a date range (both days included). Needs the Parent communication module and the View right.")]
    public async Task<ActionResult<IReadOnlyList<DeliveryLogDto>>> GetDeliveryLogs(
        [FromQuery] OutboxStatus? status,
        [FromQuery] OutboxChannel? channel,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] Guid? campusId,
        CancellationToken cancellationToken)
    {
        var query = new GetDeliveryLogsQuery { Status = status, Channel = channel, From = from, To = to, CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getDeliveryLogs.Handle(query, cancellationToken));
    }

    [HttpPost("{id:guid}/retry")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Retry a dead letter")]
    [EndpointDescription("Puts a dead-lettered message back in the queue. Needs the Parent communication module and the Edit right.")]
    public async Task<IActionResult> RetryDelivery(Guid id, CancellationToken cancellationToken)
    {
        var command = new RetryDeliveryCommand { Id = id };
        await rules.CheckAsync(command, cancellationToken);
        await retryDelivery.Handle(command, cancellationToken);
        return NoContent();
    }
}
