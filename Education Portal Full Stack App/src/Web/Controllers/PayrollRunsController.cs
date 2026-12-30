using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Commands.ApprovePayrollRun;
using EducationPortal.Application.HrPayroll.Commands.DisbursePayrollRun;
using EducationPortal.Application.HrPayroll.Commands.PreparePayrollRun;
using EducationPortal.Application.HrPayroll.Commands.RecalculatePayrollRun;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.ExportPayrollBankFile;
using EducationPortal.Application.HrPayroll.Queries.GetPayrollRun;
using EducationPortal.Application.HrPayroll.Queries.GetPayslip;
using EducationPortal.Application.HrPayroll.Queries.GetPayrollRuns;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>The monthly payroll runs of a campus (EDP-59, HR &amp; Payroll module). Each action checks the module and rights first.</summary>
[Route("api/PayrollRuns")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class PayrollRunsController(
    IRequestRules rules,
    GetPayrollRunsQueryHandler getRuns,
    GetPayrollRunQueryHandler getRun,
    PreparePayrollRunCommandHandler prepare,
    ApprovePayrollRunCommandHandler approve,
    RecalculatePayrollRunCommandHandler recalculate,
    DisbursePayrollRunCommandHandler disburse,
    GetPayslipQueryHandler getPayslip,
    IPayslipRenderer payslipRenderer,
    ExportPayrollBankFileQueryHandler exportBankFile) : ApiControllerBase
{
    [HttpGet]
    [EndpointSummary("List the payroll runs of a campus")]
    [EndpointDescription("Returns the monthly payroll runs of the campus, newest month first, with their totals. Optional status and billing month. Needs the HR & Payroll module and the View right on the campus.")]
    public async Task<ActionResult<IReadOnlyList<PayrollRunSummaryDto>>> GetRuns([FromQuery] Guid campusId, [FromQuery] PayrollRunStatus? status, [FromQuery] DateTimeOffset? month, CancellationToken cancellationToken)
    {
        // The generated client sends the month as an ISO date-time (midnight UTC), which DateOnly does not bind.
        var query = new GetPayrollRunsQuery { CampusId = campusId, Status = status, Month = month is { } at ? DateOnly.FromDateTime(at.UtcDateTime) : null };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getRuns.Handle(query, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get a payroll run")]
    [EndpointDescription("Returns one payroll run with every staff member's basic pay, loan deductions and net pay. Needs the HR & Payroll module and the View right on its campus.")]
    public async Task<ActionResult<PayrollRunDetailDto>> GetRun(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetPayrollRunQuery { RunId = id };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await getRun.Handle(query, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Prepare a monthly payroll run")]
    [EndpointDescription("Prepares the draft payroll of a campus for a billing month: the staff with a salary, less the loan instalments due. One run per campus and month. Needs the HR & Payroll module and the Create right on the campus.")]
    public async Task<ActionResult<Guid>> Prepare(PreparePayrollRunCommand command, CancellationToken cancellationToken)
    {
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await prepare.Handle(command, cancellationToken));
    }

    [HttpPost("{id:guid}/recalculate")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Recalculate a draft payroll run")]
    [EndpointDescription("Calculates a draft run afresh from the salaries, loans and leave of now. The caller becomes its preparer. An approved run is refused. Needs the HR & Payroll module and the Create right on the campus.")]
    public async Task<IActionResult> Recalculate(Guid id, CancellationToken cancellationToken)
    {
        var command = new RecalculatePayrollRunCommand { RunId = id };
        await rules.CheckAsync(command, cancellationToken);
        await recalculate.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/approve")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Approve a payroll run")]
    [EndpointDescription("A second person approves a draft run. The run becomes immutable and its loan instalments are recovered. The preparer is refused. Needs the HR & Payroll module and the Approve right on the campus.")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        var command = new ApprovePayrollRunCommand { RunId = id };
        await rules.CheckAsync(command, cancellationToken);
        await approve.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/disburse")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [EndpointSummary("Mark an approved payroll run as disbursed")]
    [EndpointDescription("The accountant marks an approved run as paid out. A draft run is refused, and a disbursed run is immutable. Needs the HR & Payroll module and the Export right on the campus.")]
    public async Task<IActionResult> Disburse(Guid id, CancellationToken cancellationToken)
    {
        var command = new DisbursePayrollRunCommand { RunId = id };
        await rules.CheckAsync(command, cancellationToken);
        await disburse.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/payslips/{staffId:guid}")]
    [Produces("application/pdf")]
    [EndpointSummary("The payslip of a staff member in an approved run")]
    [EndpointDescription("The PDF payslip of one staff member in a payroll run that is approved. A draft run has no payslips. Needs the HR & Payroll module and the View right on the run's campus.")]
    public async Task<IActionResult> GetPayslip(Guid id, Guid staffId, CancellationToken cancellationToken)
    {
        var query = new GetPayslipQuery { RunId = id, StaffId = staffId };
        await rules.CheckAsync(query, cancellationToken);
        var payslip = await getPayslip.Handle(query, cancellationToken);
        return File(payslipRenderer.Render(payslip), "application/pdf", "payslip.pdf");
    }

    [HttpGet("{id:guid}/payslips")]
    [Produces("application/zip")]
    [EndpointSummary("Download the payslips of an approved run as one ZIP")]
    [EndpointDescription("A ZIP with one PDF payslip per staff member of an approved payroll run. A draft run has no payslips. Needs the HR & Payroll module and the View right on the run's campus. Each payslip is checked the same way as a single one.")]
    public async Task<IActionResult> GetPayslips(Guid id, CancellationToken cancellationToken)
    {
        var runQuery = new GetPayrollRunQuery { RunId = id };
        await rules.CheckAsync(runQuery, cancellationToken);
        var run = await getRun.Handle(runQuery, cancellationToken);

        using var buffer = new MemoryStream();
        using (var archive = new System.IO.Compression.ZipArchive(buffer, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var line in run.Lines)
            {
                var payslip = await getPayslip.Handle(new GetPayslipQuery { RunId = id, StaffId = line.StaffId }, cancellationToken);
                var entry = archive.CreateEntry($"payslip-{line.StaffId:N}.pdf", System.IO.Compression.CompressionLevel.Optimal);
                await using var entryStream = entry.Open();
                await entryStream.WriteAsync(payslipRenderer.Render(payslip), cancellationToken);
            }
        }

        var month = run.BillingMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        return File(buffer.ToArray(), "application/zip", $"payslips-{month}.zip");
    }

    [HttpGet("{id:guid}/bank-file")]
    [Produces("text/csv")]
    [EndpointSummary("The bank transfer file of an approved run")]
    [EndpointDescription("The CSV of each staff member's net pay and bank account in an approved payroll run. Every account is audited when it is read. Needs the HR & Payroll module and the Export right on the run's campus.")]
    public async Task<IActionResult> GetBankFile(Guid id, [FromQuery] PayrollBankFileFormat format, CancellationToken cancellationToken)
    {
        var query = new ExportPayrollBankFileQuery { RunId = id, Format = format };
        await rules.CheckAsync(query, cancellationToken);
        var file = await exportBankFile.Handle(query, cancellationToken);
        Response.Headers.CacheControl = "no-store"; // the file holds bank accounts: never cached
        var month = file.BillingMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        return File(Encoding.UTF8.GetBytes(file.Csv), "text/csv; charset=utf-8", $"payroll-bank-{month}.csv");
    }
}
