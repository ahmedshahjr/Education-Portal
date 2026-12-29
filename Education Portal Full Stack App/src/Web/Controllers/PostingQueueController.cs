using EducationPortal.Application.Accounting.Commands.RetryFailedPostings;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.GetPostingQueue;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The sub-ledger posting queue of fee postings to the general ledger (Accounting module, EDP-46).</summary>
[Route("api/PostingQueue")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class PostingQueueController(
    IRequestRules rules,
    GetPostingQueueQueryHandler getQueue,
    RetryFailedPostingsCommandHandler retryFailed) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the posting queue")]
    [EndpointDescription("Returns the fee postings to the general ledger, newest first, for the campuses the user may view. Needs the Accounting module and the view right.")]
    public async Task<ActionResult<IReadOnlyList<PostingQueueItemDto>>> GetQueue(Guid? schoolId, Guid? campusId, FeePostingStatus? status, DateTime? from, DateTime? to, JournalSource? source, CancellationToken cancellationToken)
    {
        // The generated client sends ISO date-times; the calendar day of each is used.
        var query = new GetPostingQueueQuery { SchoolId = schoolId, CampusId = campusId, Status = status, From = from is { } f ? DateOnly.FromDateTime(f) : null, To = to is { } t ? DateOnly.FromDateTime(t) : null, Source = source };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getQueue.Handle(query, cancellationToken));
    }

    [HttpPost("retry-failed")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Retry failed postings")]
    [EndpointDescription("Posts again the failed fee postings the user may act on, now. Needs the Accounting module and the edit right.")]
    public async Task<ActionResult<RetryFailedPostingsResult>> RetryFailed(Guid? schoolId, CancellationToken cancellationToken)
    {
        var command = new RetryFailedPostingsCommand { SchoolId = schoolId };
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await retryFailed.Handle(command, cancellationToken));
    }
}
