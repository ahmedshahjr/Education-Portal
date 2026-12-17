using System.Text.Json;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentImport.Common;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentImport.Queries.GetStudentImportErrorReport;

/// <summary>
/// The error report of one import in the history (EDP-32) as a workbook: the row, the column and the message of each error.
/// A batch that imported everything gives a report with no rows. A batch of another school is not found (404), and the
/// campus must be one the user may export from. Needs the Students module with the Export right.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Export)]
public record GetStudentImportErrorReportQuery
{
    public Guid BatchId { get; init; }
}

public class GetStudentImportErrorReportQueryValidator : AbstractValidator<GetStudentImportErrorReportQuery>
{
    public GetStudentImportErrorReportQueryValidator()
    {
        RuleFor(q => q.BatchId).NotEmpty();
    }
}

public class GetStudentImportErrorReportQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly IStudentWorkbook _workbook;

    public GetStudentImportErrorReportQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IStudentWorkbook workbook)
    {
        _context = context;
        _campusAccess = campusAccess;
        _workbook = workbook;
    }

    public async Task<byte[]> Handle(GetStudentImportErrorReportQuery request, CancellationToken cancellationToken)
    {
        // The query filters keep another school's batch out: it is "not found", as for every public id.
        var batchId = await _context.StudentImportBatches.ResolveIdAsync(request.BatchId, cancellationToken);
        var batch = await _context.StudentImportBatches
            .AsNoTracking()
            .FirstAsync(b => b.Id == batchId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(batch.CampusId, ModuleCode.Students, AccessRight.Export, cancellationToken);

        var errors = batch.ErrorReport is null
            ? new List<StudentImportRowError>()
            : JsonSerializer.Deserialize<List<StudentImportRowError>>(batch.ErrorReport) ?? [];

        return _workbook.CreateErrorReport(errors);
    }
}
