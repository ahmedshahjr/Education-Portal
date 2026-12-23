using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentImport.Commands.CommitStudentImport;
using EducationPortal.Application.StudentImport.Commands.PreviewStudentImport;
using EducationPortal.Application.StudentImport.Common;
using EducationPortal.Application.StudentImport.Queries.GetStudentImportBatches;
using EducationPortal.Application.StudentImport.Queries.GetStudentImportErrorReport;
using EducationPortal.Application.StudentImport.Queries.GetStudentImportTemplate;
using EducationPortal.Domain.Enums;
using EducationPortal.Web.Filters;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EducationPortal.Web.Controllers;

/// <summary>
/// Bulk student import of the current school (EDP-32): the Excel template, a dry-run preview of an uploaded file, and the
/// atomic commit. The campus is named in the form and checked on every request.
/// </summary>
[Route("api/StudentImports")]
[Microsoft.AspNetCore.Authorization.Authorize]
public class StudentImportsController(
    IRequestRules rules,
    PreviewStudentImportCommandHandler preview,
    CommitStudentImportCommandHandler commit,
    GetStudentImportTemplateQueryHandler template,
    GetStudentImportBatchesQueryHandler batches,
    GetStudentImportErrorReportQueryHandler errorReport) : ApiControllerBase
{
    private const string WorkbookContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet("template")]
    [EndpointSummary("Download the student import template")]
    [EndpointDescription("Returns the blank .xlsx template with the column names. Needs the Students module and the Export right.")]
    [Produces(WorkbookContentType)]
    public async Task<IActionResult> GetTemplate(CancellationToken cancellationToken)
    {
        var query = new GetStudentImportTemplateQuery();
        await rules.CheckAsync(query, cancellationToken);
        var bytes = await template.Handle(query, cancellationToken);
        return File(bytes, WorkbookContentType, "students-import-template.xlsx");
    }

    [HttpPost("preview")]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [RequestSizeLimit(StudentImportColumns.MaximumFileBytes + SchoolPhotoForm.EnvelopeAllowance)]
    [EndpointSummary("Check a student import file")]
    [EndpointDescription("Checks each row of the uploaded .xlsx file for the given campus and returns the counts and every error, without saving anything. Needs the Students module and the Create right.")]
    [ProducesResponseType(typeof(StudentImportPreviewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentImportPreviewDto>> Preview([FromForm] StudentImportForm form, CancellationToken cancellationToken)
    {
        var command = new PreviewStudentImportCommand { CampusId = form.CampusId, Content = await StudentImportForm.ReadAsync(form.File, cancellationToken) };
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await preview.Handle(command, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiforgeryToken] // SEC-WEB-03: unsafe requests need the token
    [RequestSizeLimit(StudentImportColumns.MaximumFileBytes + SchoolPhotoForm.EnvelopeAllowance)]
    [EndpointSummary("Import the students of a file")]
    [EndpointDescription("Creates every student of the uploaded .xlsx file in one transaction, with campus membership and the class enrolment. If any row has an error, nothing is saved. Needs the Students module and the Create right.")]
    [ProducesResponseType(typeof(StudentImportCommitDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentImportCommitDto>> Commit([FromForm] StudentImportForm form, CancellationToken cancellationToken)
    {
        var command = new CommitStudentImportCommand { CampusId = form.CampusId, Content = await StudentImportForm.ReadAsync(form.File, cancellationToken) };
        await rules.CheckAsync(command, cancellationToken);
        return Ok(await commit.Handle(command, cancellationToken));
    }

    [HttpGet("batches")]
    [EndpointSummary("List the student imports")]
    [EndpointDescription("Returns the school's student imports, newest first, with their counts and outcome. Optionally only one campus, one outcome and an imported-date range. Needs the Students module and the View right.")]
    [ProducesResponseType(typeof(IReadOnlyList<StudentImportBatchDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentImportBatchDto>>> ListBatches(
        [FromQuery] Guid? campusId,
        [FromQuery] StudentImportOutcome? outcome,
        [FromQuery] DateOnly? importedFrom,
        [FromQuery] DateOnly? importedTo,
        CancellationToken cancellationToken)
    {
        var query = new GetStudentImportBatchesQuery { CampusId = campusId, Outcome = outcome, ImportedFrom = importedFrom, ImportedTo = importedTo };
        await rules.CheckAsync(query, cancellationToken);
        return Ok(await batches.Handle(query, cancellationToken));
    }

    [HttpGet("batches/{batchId:guid}/errors")]
    [EndpointSummary("Download the error report of a student import")]
    [EndpointDescription("Returns an .xlsx workbook with the row, column and message of each error of the import. Needs the Students module and the Export right.")]
    [Produces(WorkbookContentType)]
    public async Task<IActionResult> GetErrorReport(Guid batchId, CancellationToken cancellationToken)
    {
        var query = new GetStudentImportErrorReportQuery { BatchId = batchId };
        await rules.CheckAsync(query, cancellationToken);
        var bytes = await errorReport.Handle(query, cancellationToken);
        return File(bytes, WorkbookContentType, "student-import-errors.xlsx");
    }
}

/// <summary>The multipart form of an import: the campus and the .xlsx file.</summary>
public sealed class StudentImportForm
{
    public Guid CampusId { get; init; }

    public IFormFile? File { get; init; }

    internal static async Task<byte[]> ReadAsync(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return [];
        }

        await using var stream = file.OpenReadStream();
        using var memory = new MemoryStream();
        await stream.CopyToAsync(memory, cancellationToken);
        return memory.ToArray();
    }
}
