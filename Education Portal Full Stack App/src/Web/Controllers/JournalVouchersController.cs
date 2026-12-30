using EducationPortal.Application.Accounting.Commands.ApproveJournalVoucher;
using EducationPortal.Application.Accounting.Commands.PostJournalVoucher;
using EducationPortal.Application.Accounting.Commands.ReverseJournalVoucher;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.GetJournalVoucher;
using EducationPortal.Application.Accounting.Queries.GetJournalVouchers;
using EducationPortal.Application.Common.Security;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Manual journal vouchers (Accounting module, EDP-45). Posted vouchers are never edited; a correction is a reversal.</summary>
[Route("api/JournalVouchers")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class JournalVouchersController(
    IRequestRules rules,
    GetJournalVouchersQueryHandler getVouchers,
    GetJournalVoucherQueryHandler getVoucher,
    PostJournalVoucherCommandHandler postVoucher,
    ReverseJournalVoucherCommandHandler reverseVoucher,
    ApproveJournalVoucherCommandHandler approveVoucher) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List vouchers")]
    [EndpointDescription("Returns the school's vouchers, newest first, for the campuses the user may view. Needs the Accounting module.")]
    public async Task<ActionResult<IReadOnlyList<JournalVoucherDto>>> GetVouchers(Guid? schoolId, Guid? campusId, CancellationToken cancellationToken)
    {
        var query = new GetJournalVouchersQuery { SchoolId = schoolId, CampusId = campusId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getVouchers.Handle(query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Read a voucher")]
    [EndpointDescription("Returns a voucher with its lines. Needs the Accounting module and the view right on its campus.")]
    public async Task<ActionResult<JournalVoucherDetailDto>> GetVoucher(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var query = new GetJournalVoucherQuery { SchoolId = schoolId, VoucherId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getVoucher.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Post a voucher")]
    [EndpointDescription("Posts a balanced voucher to a campus. Needs the Accounting module and the create right on the campus.")]
    public async Task<ActionResult<Guid>> PostVoucher(Guid? schoolId, PostJournalVoucherCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await postVoucher.Handle(request, cancellationToken));
    }

    [HttpPost("{id:guid}/reverse")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Reverse a voucher")]
    [EndpointDescription("Posts a reversing voucher dated today and marks the original reversed. The poster cannot approve it. Needs the Approve right.")]
    public async Task<ActionResult<Guid>> ReverseVoucher(Guid? schoolId, Guid id, ReverseJournalVoucherCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, VoucherId = id };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await reverseVoucher.Handle(request, cancellationToken));
    }

    [HttpPost("{id:guid}/approve")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Approve a voucher")]
    [EndpointDescription("Records a second person's approval of a posted voucher. The poster cannot approve it. Needs the Accounting module and the Approve right on the campus.")]
    public async Task<IActionResult> ApproveVoucher(Guid? schoolId, Guid id, CancellationToken cancellationToken)
    {
        var command = new ApproveJournalVoucherCommand { SchoolId = schoolId, VoucherId = id };
        await rules.CheckAsync(command, cancellationToken);
        await approveVoucher.Handle(command, cancellationToken);
        return NoContent();
    }
}
