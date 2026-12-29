using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.StudentDirectory.Common;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentDirectory;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;

namespace EducationPortal.Application.StudentDirectory.Queries.ExportStudentDirectory;

/// <summary>
/// Exports the student directory as CSV (EDP-30): the same rows, filters and teacher limits as the list. Every export is written
/// to the security audit log with the number of rows, never the names. Needs the Students module with the Export right, on every
/// campus whose students are written.
/// </summary>
[Authorize(Module = ModuleCode.Students, Right = AccessRight.Export)]
public record ExportStudentDirectoryQuery
{
    /// <summary>Matches part of the first, middle or last name. Optional.</summary>
    public string? Search { get; init; }

    /// <summary>Only students enrolled on this campus. Optional.</summary>
    public Guid? CampusId { get; init; }

    /// <summary>Only students with this status. Optional.</summary>
    public StudentStatus? Status { get; init; }

    /// <summary>Only students of this gender. Optional.</summary>
    public Gender? Gender { get; init; }

    /// <summary>Only students enrolled in a class of this academic year. Optional.</summary>
    public string? AcademicYear { get; init; }

    /// <summary>Only students enrolled in a class of this grade (level). Optional.</summary>
    public ClassLevel? Grade { get; init; }

    /// <summary>Only students on the roster of this section. Optional.</summary>
    public Guid? SectionId { get; init; }
}

public class ExportStudentDirectoryQueryValidator : AbstractValidator<ExportStudentDirectoryQuery>
{
    public ExportStudentDirectoryQueryValidator()
    {
        RuleFor(q => q.Search).MaximumLength(UserDetails.NameMaxLength);
        RuleFor(q => q.CampusId).NotEqual(Guid.Empty).When(q => q.CampusId is not null);
        RuleFor(q => q.Status).IsInEnum().When(q => q.Status is not null);
        RuleFor(q => q.Gender).IsInEnum().When(q => q.Gender is not null);
        RuleFor(q => q.AcademicYear).MaximumLength(ClassOffering.AcademicYearMaxLength).When(q => !string.IsNullOrWhiteSpace(q.AcademicYear));
    }
}

public sealed record StudentDirectoryExportDto(string Csv, int Rows);

public class ExportStudentDirectoryQueryHandler
{
    private readonly GetStudentDirectoryQueryHandler _directory;
    private readonly ISecurityAuditLog _auditLog;

    public ExportStudentDirectoryQueryHandler(GetStudentDirectoryQueryHandler directory, ISecurityAuditLog auditLog)
    {
        _directory = directory;
        _auditLog = auditLog;
    }

    public async Task<StudentDirectoryExportDto> Handle(ExportStudentDirectoryQuery request, CancellationToken cancellationToken)
    {
        var rows = await _directory.Handle(
            new GetStudentDirectoryQuery
            {
                Search = request.Search,
                CampusId = request.CampusId,
                Status = request.Status,
                Gender = request.Gender,
                AcademicYear = request.AcademicYear,
                Grade = request.Grade,
                SectionId = request.SectionId,
                CampusRight = AccessRight.Export,
            },
            cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.StudentDirectoryExported,
            SecurityAuditOutcome.Success,
            targetType: nameof(StudentProfile),
            details: $"rows={rows.Count}");

        return new StudentDirectoryExportDto(StudentDirectoryCsv.Build(rows), rows.Count);
    }
}
