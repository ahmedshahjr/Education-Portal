using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.ExportFinancialStatementCsv;
using EducationPortal.Application.Accounting.Queries.ExportFinancialStatementExcel;
using EducationPortal.Application.Accounting.Queries.ExportFinancialStatementPdf;
using EducationPortal.Application.Accounting.Queries.GetAccountLedger;
using EducationPortal.Application.Accounting.Queries.GetFinancialStatement;
using EducationPortal.Application.Common.Security;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>
/// Financial statements and account ledgers built from posted journal lines (Accounting module, EDP-47). The period is read as
/// ISO date-times, which the generated client sends, and the calendar day of each is used.
/// </summary>
[Route("api/FinancialStatements")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class FinancialStatementsController(
    IRequestRules rules,
    GetFinancialStatementQueryHandler getStatement,
    GetAccountLedgerQueryHandler getLedger,
    ExportFinancialStatementCsvQueryHandler exportStatement,
    ExportFinancialStatementPdfQueryHandler exportPdf,
    ExportFinancialStatementExcelQueryHandler exportExcel) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("Read a financial statement")]
    [EndpointDescription("Returns the trial balance, profit and loss or balance sheet for the period, from posted journal lines. Without a campus it covers every campus the user may view. Needs the Accounting module and the view right.")]
    public async Task<ActionResult<FinancialStatementDto>> GetStatement(
        Guid? schoolId,
        Guid? campusId,
        FinancialStatementKind kind,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken)
    {
        var query = new GetFinancialStatementQuery { SchoolId = schoolId, CampusId = campusId, Kind = kind, From = DateOnly.FromDateTime(from), To = DateOnly.FromDateTime(to) };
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
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken)
    {
        var query = new ExportFinancialStatementCsvQuery { SchoolId = schoolId, CampusId = campusId, Kind = kind, From = DateOnly.FromDateTime(from), To = DateOnly.FromDateTime(to) };
        await rules.CheckAsync(query, cancellationToken);
        var csv = await exportStatement.Handle(query, cancellationToken);
        var bytes = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(csv);
        return File(bytes, "text/csv; charset=utf-8", $"{kind}-{from:yyyyMMdd}-{to:yyyyMMdd}.csv");
    }

    [HttpGet("export/pdf")]
    [Produces("application/pdf")]
    [EndpointSummary("Export a financial statement as PDF")]
    [EndpointDescription("Returns the trial balance, profit and loss or balance sheet for the period as a PDF, with the rows and totals of the screen. Needs the Accounting module and the export right.")]
    public async Task<IActionResult> ExportStatementPdf(
        Guid? schoolId,
        Guid? campusId,
        FinancialStatementKind kind,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken)
    {
        var query = new ExportFinancialStatementPdfQuery { SchoolId = schoolId, CampusId = campusId, Kind = kind, From = DateOnly.FromDateTime(from), To = DateOnly.FromDateTime(to) };
        await rules.CheckAsync(query, cancellationToken);
        var bytes = await exportPdf.Handle(query, cancellationToken);
        return File(bytes, "application/pdf", $"{kind}-{from:yyyyMMdd}-{to:yyyyMMdd}.pdf");
    }

    [HttpGet("export/excel")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [EndpointSummary("Export a financial statement as an Excel workbook")]
    [EndpointDescription("Returns the trial balance, profit and loss or balance sheet for the period as an .xlsx workbook, with the rows and totals of the screen and amounts as numbers. Needs the Accounting module and the export right.")]
    public async Task<IActionResult> ExportStatementExcel(
        Guid? schoolId,
        Guid? campusId,
        FinancialStatementKind kind,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken)
    {
        var query = new ExportFinancialStatementExcelQuery { SchoolId = schoolId, CampusId = campusId, Kind = kind, From = DateOnly.FromDateTime(from), To = DateOnly.FromDateTime(to) };
        await rules.CheckAsync(query, cancellationToken);
        var bytes = await exportExcel.Handle(query, cancellationToken);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{kind}-{from:yyyyMMdd}-{to:yyyyMMdd}.xlsx");
    }

    [HttpGet("accounts/{id:guid}/ledger")]
    [EndpointSummary("Read an account ledger")]
    [EndpointDescription("Returns an account's posted lines for the period with the opening and running balances. Needs the Accounting module and the view right.")]
    public async Task<ActionResult<AccountLedgerDto>> GetLedger(
        Guid? schoolId,
        Guid id,
        Guid? campusId,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken)
    {
        var query = new GetAccountLedgerQuery { SchoolId = schoolId, AccountId = id, CampusId = campusId, From = DateOnly.FromDateTime(from), To = DateOnly.FromDateTime(to) };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getLedger.Handle(query, cancellationToken));
    }
}
