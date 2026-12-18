using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Commands.AccrueLateFines;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Fees.Commands.SplitFeeInvoice;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoices;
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
    AccrueLateFinesCommandHandler accrueLateFines) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List fee invoices")]
    [EndpointDescription("Returns the fee invoices of the campuses the user may see. Needs the Fees module with the View right.")]
    public async Task<ActionResult<IReadOnlyList<FeeInvoiceDto>>> GetFeeInvoices([FromQuery] GetFeeInvoicesQuery query, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getInvoices.Handle(query, cancellationToken));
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
}
