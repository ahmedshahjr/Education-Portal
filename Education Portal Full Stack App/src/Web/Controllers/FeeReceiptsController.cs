using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Fees.Commands.ReverseFeeReceipt;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeReceipts;
using EducationPortal.Application.Fees.Queries.GetFeeReceiptPdf;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Counter collection of fee payments and their receipts (Fees module, EDP-42).</summary>
[Route("api/FeeReceipts")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class FeeReceiptsController(
    IRequestRules rules,
    CollectFeePaymentCommandHandler collectPayment,
    ReverseFeeReceiptCommandHandler reverseReceipt,
    GetFeeReceiptsQueryHandler getReceipts,
    GetFeeReceiptPdfQueryHandler getReceiptPdf) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List counter receipts")]
    [EndpointDescription("Returns the receipts of the campuses the user may see, newest first, with whether each was reversed. Filter by campus. Needs the Fees module with the View right.")]
    public async Task<ActionResult<IReadOnlyList<FeeReceiptDto>>> GetFeeReceipts([FromQuery] GetFeeReceiptsQuery query, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getReceipts.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Collect a fee payment at the counter")]
    [EndpointDescription("Takes a payment against an invoice's balance and returns its receipt. A repeated request with the same idempotency key returns the first receipt. Needs the Fees module with the Create right on the invoice's campus.")]
    public async Task<ActionResult<CollectFeePaymentResult>> CollectFeePayment(CollectFeePaymentCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await collectPayment.Handle(command, cancellationToken));
    }

    [HttpGet("{id:guid}/pdf")]
    [Produces("application/pdf")]
    [EndpointSummary("Download a counter receipt as PDF")]
    [EndpointDescription("Returns the receipt as a one-page PDF. Needs the Fees module with the View right on the receipt's campus.")]
    public async Task<IActionResult> GetFeeReceiptPdf(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetFeeReceiptPdfQuery { ReceiptId = id };
        await rules.CheckAsync(query, cancellationToken);
        var (content, fileName) = await getReceiptPdf.Handle(query, cancellationToken);
        return File(content, "application/pdf", fileName);
    }

    [HttpPost("{id:guid}/reversal")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Reverse a counter receipt")]
    [EndpointDescription("Reverses a receipt with a reason and gives the amount back to the invoice's balance. The collector cannot approve their own reversal, and a receipt is reversed once. Needs the Fees module with the Approve right on the receipt's campus.")]
    public async Task<IActionResult> ReverseFeeReceipt(Guid id, ReverseFeeReceiptCommand command, CancellationToken cancellationToken)
    {
        var request = command with { ReceiptId = id };
        await rules.CheckAsync(request, cancellationToken);
        await reverseReceipt.Handle(request, cancellationToken);
        return NoContent();
    }
}
