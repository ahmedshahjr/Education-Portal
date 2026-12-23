using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.ExportFinancialStatementCsv;
using EducationPortal.Application.Accounting.Queries.GetAccountLedger;
using EducationPortal.Application.Accounting.Queries.GetFinancialStatement;
using EducationPortal.Application.Common.Security;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>Financial statements and account ledgers built from posted journal lines (Accounting module, EDP-47).</summary>
[Route("api/FinancialStatements")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class FinancialStatementsController(
    IRequestRules rules,
    GetFinancialStatementQueryHandler getStatement,
    GetAccountLedgerQueryHandler getLedger,
    ExportFinancialStatementCsvQueryHandler exportStatement) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("Read a financial statement")]
    [EndpointDescription("Returns the trial balance, profit and loss or balance sheet for the period, from posted journal lines. Without a campus it covers every campus the user may view. Needs the Accounting module and the view right.")]
    public async Task<ActionResult<FinancialStatementDto>> GetStatement(
        Guid? schoolId,
        Guid? campusId,
        FinancialStatementKind kind,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var query = new GetFinancialStatementQuery { SchoolId = schoolId, CampusId = campusId, Kind = kind, From = from, To = to };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getStatement.Handle(query, cancellationToken));
    }

    [HttpGet("export")]
    [Produces("text/csv")]
    [EndpointSummary("Export a financial statement as CSV")]
    [EndpointDescription("Returns the trial balance, profit and loss or balance sheet for the period as a CSV file, with the rows and totals of the screen. Needs the Accounting module and the export right.")]
    public async Task<IActionResult> ExportStatement(
        Guid? schoolId,
        Guid? campusId,
        FinancialStatementKind kind,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var query = new ExportFinancialStatementCsvQuery { SchoolId = schoolId, CampusId = campusId, Kind = kind, From = from, To = to };
        await rules.CheckAsync(query, cancellationToken);
        var csv = await exportStatement.Handle(query, cancellationToken);
        var bytes = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(csv);
        return File(bytes, "text/csv; charset=utf-8", $"{kind}-{from:yyyyMMdd}-{to:yyyyMMdd}.csv");
    }

    [HttpGet("accounts/{id:guid}/ledger")]
    [EndpointSummary("Read an account ledger")]
    [EndpointDescription("Returns an account's posted lines for the period with the opening and running balances. Needs the Accounting module and the view right.")]
    public async Task<ActionResult<AccountLedgerDto>> GetLedger(
        Guid? schoolId,
        Guid id,
        Guid? campusId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var query = new GetAccountLedgerQuery { SchoolId = schoolId, AccountId = id, CampusId = campusId, From = from, To = to };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getLedger.Handle(query, cancellationToken));
    }
}
