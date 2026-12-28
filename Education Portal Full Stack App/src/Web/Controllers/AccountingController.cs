using EducationPortal.Application.Accounting.Commands.CreateLedgerAccount;
using EducationPortal.Application.Accounting.Commands.RecordBankPayout;
using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.UpdateLedgerAccount;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.GetLedgerAccounts;
using EducationPortal.Application.Accounting.Queries.GetPayoutReconciliation;
using EducationPortal.Application.Common.Security;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The chart of accounts of a school (Accounting module, EDP-44). The master tenant names the school with <c>schoolId</c>.</summary>
[Route("api/Accounting")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class AccountingController(
    IRequestRules rules,
    GetLedgerAccountsQueryHandler getAccounts,
    CreateLedgerAccountCommandHandler createAccount,
    UpdateLedgerAccountCommandHandler updateAccount,
    EnsureDefaultChartOfAccountsCommandHandler ensureDefaultChart,
    RecordBankPayoutCommandHandler recordPayout,
    GetPayoutReconciliationQueryHandler getReconciliation) : ApiControllerBase
{
    [HttpGet("accounts")]
    [EndpointSummary("List the chart of accounts")]
    [EndpointDescription("Returns the school's accounts by number, with each account's parent and whether it takes postings. Needs the Accounting module.")]
    public async Task<ActionResult<IReadOnlyList<LedgerAccountDto>>> GetAccounts(Guid? schoolId, CancellationToken cancellationToken)
    {
        var query = new GetLedgerAccountsQuery { SchoolId = schoolId };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getAccounts.Handle(query, cancellationToken));
    }

    [HttpPost("accounts")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Add an account")]
    [EndpointDescription("Adds an account under a parent, or a tier 1 root. Numbers are unique in the school. Needs the Accounting module.")]
    public async Task<ActionResult<Guid>> CreateAccount(Guid? schoolId, CreateLedgerAccountCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId };
        await rules.CheckAsync(request, cancellationToken);
        return Ok(await createAccount.Handle(request, cancellationToken));
    }

    [HttpPut("accounts/{id:guid}")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [EndpointSummary("Change an account")]
    [EndpointDescription("Changes an account's name or switches it on or off. The number, type and parent never change. Needs the Accounting module.")]
    public async Task<IActionResult> UpdateAccount(Guid? schoolId, Guid id, UpdateLedgerAccountCommand command, CancellationToken cancellationToken)
    {
        var request = command with { SchoolId = schoolId, AccountId = id };
        await rules.CheckAsync(request, cancellationToken);
        await updateAccount.Handle(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("accounts/default")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Add the standard chart")]
    [EndpointDescription("Adds the standard chart of accounts to the school, each account whose number is missing. Returns how many were added. Needs the Accounting module.")]
    public async Task<ActionResult<int>> EnsureDefaultChart(Guid? schoolId, CancellationToken cancellationToken)
    {
        var command = new EnsureDefaultChartOfAccountsCommand { SchoolId = schoolId };
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await ensureDefaultChart.Handle(command, cancellationToken));
    }

    [HttpPost("payouts")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Record a bank or gateway payout")]
    [EndpointDescription("Records a payout the bank or a gateway reports as paid to the school on a campus. The reference is unique in the school. Needs the Accounting module with the Create right on the campus.")]
    public async Task<ActionResult<Guid>> RecordPayout(RecordBankPayoutCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await recordPayout.Handle(command, cancellationToken));
    }

    [HttpGet("reconciliation")]
    [EndpointSummary("Bank and gateway payout reconciliation")]
    [EndpointDescription("Compares the payouts booked out of the bank and gateway clearing account with the payouts recorded from the statements, as at a date. Zero drift means they agree. Needs the Accounting module with the View right.")]
    public async Task<ActionResult<PayoutReconciliationDto>> GetReconciliation(Guid? schoolId, Guid? campusId, DateTime asAt, CancellationToken cancellationToken)
    {
        var query = new GetPayoutReconciliationQuery { SchoolId = schoolId, CampusId = campusId, AsAt = DateOnly.FromDateTime(asAt) };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getReconciliation.Handle(query, cancellationToken));
    }
}
