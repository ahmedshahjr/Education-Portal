using System.Text;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.ExportFeeAgingReport;
using EducationPortal.Application.Fees.Queries.GetFeeAgingReport;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The defaulter aging report of student fees (Fees module, EDP-42).</summary>
[Route("api/FeeAgingReport")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class FeeAgingReportController(
    IRequestRules rules,
    GetFeeAgingReportQueryHandler getReport,
    ExportFeeAgingReportQueryHandler exportReport) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("Defaulter aging report")]
    [EndpointDescription("Returns the overdue fee balances of the campuses the user may see in four buckets by days past due, with the overdue invoices. Filter by campus. Needs the Fees module with the View right.")]
    public async Task<ActionResult<FeeAgingReportDto>> GetFeeAgingReport([FromQuery] GetFeeAgingReportQuery query, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getReport.Handle(query, cancellationToken));
    }

    [HttpGet("export")]
    [EndpointSummary("Export the defaulter aging report as CSV")]
    [EndpointDescription("Downloads the same rows as the aging report as a CSV file. Needs the Fees module with the Export right.")]
    public async Task<IActionResult> ExportFeeAgingReport([FromQuery] ExportFeeAgingReportQuery query, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(query, cancellationToken);
        var csv = await exportReport.Handle(query, cancellationToken);
        // A byte order mark so spreadsheets read the non-Latin names and bucket labels as UTF-8.
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "fee-aging-report.csv");
    }
}
