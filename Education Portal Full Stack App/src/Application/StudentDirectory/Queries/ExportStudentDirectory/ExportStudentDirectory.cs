using System.Globalization;
using System.Text;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentDirectory;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentDirectory.Queries.ExportStudentDirectory;

/// <summary>
/// The student directory of one campus as CSV (EDP-30), with the same filters as the directory. One campus at a time, because the
/// Export right is checked per campus. The export holds personal data, so it is audited (SEC-LOG-03). Identity numbers are never
/// in it. Needs the Students module with the Export right.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Export)]
public record ExportStudentDirectoryQuery(GetStudentDirectoryQuery Filter);

public sealed record StudentDirectoryExportDto(string FileName, string Csv);

public class ExportStudentDirectoryQueryValidator : AbstractValidator<ExportStudentDirectoryQuery>
{
    public ExportStudentDirectoryQueryValidator()
    {
        RuleFor(q => q.Filter).SetValidator(new GetStudentDirectoryQueryValidator());
        RuleFor(q => q.Filter.CampusId)
            .NotNull()
            .WithMessage(_ => ValidationMessages.StudentDirectoryExportNeedsCampus);
    }
}

public class ExportStudentDirectoryQueryHandler
{
    private static readonly string[] Header =
    [
        "Admission number", "First name", "Middle name", "Last name", "Gender", "Status", "Class applied", "Admission date",
        "Campus", "Academic year", "Roll number", "Guardian phone",
    ];

    private readonly IApplicationDbContext _context;
    private readonly GetStudentDirectoryQueryHandler _directory;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;

    public ExportStudentDirectoryQueryHandler(
        IApplicationDbContext context,
        GetStudentDirectoryQueryHandler directory,
        ICampusAccess campusAccess,
        ISecurityAuditLog auditLog)
    {
        _context = context;
        _directory = directory;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
    }

    public async Task<StudentDirectoryExportDto> Handle(ExportStudentDirectoryQuery request, CancellationToken cancellationToken)
    {
        // The validator has already refused a missing campus, so it is set here.
        var campusPublicId = request.Filter.CampusId!.Value;
        var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Students, AccessRight.Export, cancellationToken);

        var rows = await _directory.Handle(request.Filter, cancellationToken);

        var csv = new StringBuilder();
        csv.AppendLine(string.Join(',', Header.Select(Cell)));
        foreach (var row in rows)
        {
            csv.AppendLine(string.Join(',', new[]
            {
                row.AdmissionNumber,
                row.FirstName,
                row.MiddleName,
                row.LastName,
                row.Gender.ToString(),
                row.Status.ToString(),
                row.ClassApplied,
                row.AdmissionDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                row.CampusName,
                row.AcademicYear,
                row.RollNumber,
                row.GuardianPhone,
            }.Select(Cell)));
        }

        await _auditLog.WriteAsync(
            SecurityAuditEventType.StudentDirectoryExported,
            SecurityAuditOutcome.Success,
            targetType: nameof(Campus),
            targetId: campusId.ToString(CultureInfo.InvariantCulture),
            details: $"rows={rows.Count}");

        return new StudentDirectoryExportDto($"students-{DateOnly.FromDateTime(DateTime.UtcNow):yyyy-MM-dd}.csv", csv.ToString());
    }

    /// <summary>
    /// One CSV cell. A value that starts with a formula character is prefixed with an apostrophe so a spreadsheet does not run it
    /// (CSV injection), and a value with a comma, a quote or a line break is quoted.
    /// </summary>
    public static string Cell(string? value)
    {
        var text = value ?? string.Empty;
        if (text.Length > 0 && "=+-@\t\r".Contains(text[0], StringComparison.Ordinal))
        {
            text = "'" + text;
        }

        return text.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + text.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : text;
    }
}
