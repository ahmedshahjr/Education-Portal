using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Commands.AccrueLateFines;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Fees.Commands.SplitFeeInvoice;
using EducationPortal.Application.Fees.Commands.VoidFeeInvoice;
using EducationPortal.Application.Fees.Commands.WaiveLateFine;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoices;
using EducationPortal.Application.Fees.Queries.GetFeeInvoiceDetail;
using EducationPortal.Application.Fees.Queries.GetFeeInvoicePdf;
using EducationPortal.Application.Fees.Queries.GetFeeInvoicesPdf;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Student fee invoices: bulk billing, installments and the overdue sweep (Fees module, EDP-41).</summary>
[Route("api/FeeInvoices")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class FeeInvoicesController(
    IRequestRules rules,
    GetFeeInvoicesQueryHandler getInvoices,
    BillFeesCommandHandler billFees,
    SplitFeeInvoiceCommandHandler splitInvoice,
    AccrueLateFinesCommandHandler accrueLateFines,
    GetFeeInvoicePdfQueryHandler getInvoicePdf,
    GetFeeInvoicesPdfQueryHandler getInvoicesPdf,
    GetFeeInvoiceDetailQueryHandler getInvoiceDetail,
    VoidFeeInvoiceCommandHandler voidInvoice,
    WaiveLateFineCommandHandler waiveLateFine) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List fee invoices")]
    [EndpointDescription("Returns the fee invoices of the campuses the user may see. Needs the Fees module with the View right.")]
    public async Task<ActionResult<IReadOnlyList<FeeInvoiceDto>>> GetFeeInvoices([FromQuery] GetFeeInvoicesQuery query, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getInvoices.Handle(query, cancellationToken));
    }

    [HttpGet("pdf")]
    [Produces("application/pdf")]
    [EndpointSummary("Download the fee invoices of a campus and period as one PDF")]
    [EndpointDescription("Returns one PDF with a page per invoice of the campus for the billing period, voided invoices left out. Needs the Fees module with the View right on that campus.")]
    public async Task<IActionResult> GetFeeInvoicesPdf([FromQuery] GetFeeInvoicesPdfQuery query, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(query, cancellationToken);
        var (content, fileName) = await getInvoicesPdf.Handle(query, cancellationToken);
        return File(content, "application/pdf", fileName);
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get one fee invoice with its lines and receipts")]
    [EndpointDescription("Returns the invoice header, its fee head lines and the receipts against it. Needs the Fees module with the View right on the invoice's campus.")]
    public async Task<ActionResult<FeeInvoiceDetailDto>> GetFeeInvoice(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetFeeInvoiceDetailQuery { InvoiceId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getInvoiceDetail.Handle(query, cancellationToken));
    }

    [HttpGet("{id:guid}/pdf")]
    [Produces("application/pdf")]
    [EndpointSummary("Download a fee invoice as PDF")]
    [EndpointDescription("Returns the invoice as a PDF document. Needs the Fees module with the View right on the invoice's campus.")]
    public async Task<IActionResult> GetFeeInvoicePdf(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetFeeInvoicePdfQuery { InvoiceId = id };
        await rules.CheckAsync(query, cancellationToken);
        var (content, fileName) = await getInvoicePdf.Handle(query, cancellationToken);
        return File(content, "application/pdf", fileName);
    }

    [HttpPost("bill")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Bulk bill a campus for a period")]
    [EndpointDescription("Issues one invoice per active student for the period, idempotently. Needs the Fees module with the Create right on the campus.")]
    public async Task<ActionResult<BillFeesResult>> BillFees(BillFeesCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await billFees.Handle(command, cancellationToken));
    }

    [HttpPost("{id:guid}/installments")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Split an invoice into installments")]
    [EndpointDescription("Splits an issued invoice into 2 to 6 installments, the first taking the remainder. Needs the Fees module with the Edit right on the campus.")]
    public async Task<IActionResult> SplitFeeInvoice(Guid id, SplitFeeInvoiceCommand command, CancellationToken cancellationToken)
    {
        var request = command with { InvoiceId = id };
        await rules.CheckAsync(request, cancellationToken);
        await splitInvoice.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("late-fines")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Run the overdue sweep")]
    [EndpointDescription("Marks past-due unpaid invoices overdue and accrues their capped late fines. Needs the Fees module with the Edit right.")]
    public async Task<ActionResult<int>> AccrueLateFines(AccrueLateFinesCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await accrueLateFines.Handle(command, cancellationToken));
    }

    [HttpPost("{id:guid}/void")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Void a fee invoice")]
    [EndpointDescription("Voids an invoice with a reason. The invoice is kept, its balance goes to zero, and a reversing ledger entry is posted if it was posted. An invoice with payments is refused until they are reversed. Needs the Fees module with the Approve right on the invoice's campus.")]
    public async Task<IActionResult> VoidFeeInvoice(Guid id, VoidFeeInvoiceCommand command, CancellationToken cancellationToken)
    {
        var request = command with { InvoiceId = id };
        await rules.CheckAsync(request, cancellationToken);
        await voidInvoice.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/late-fine-waiver")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Waive an invoice's late fine")]
    [EndpointDescription("Waives the unpaid late fine with a reason; no later sweep adds another. Needs the Fees module with the Approve right on the invoice's campus.")]
    public async Task<IActionResult> WaiveLateFine(Guid id, WaiveLateFineCommand command, CancellationToken cancellationToken)
    {
        var request = command with { InvoiceId = id };
        await rules.CheckAsync(request, cancellationToken);
        await waiveLateFine.Handle(request, cancellationToken);
        return NoContent();
    }
}
