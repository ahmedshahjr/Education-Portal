using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One commit of a bulk student import (EDP-32, history): when it ran, on which campus, how many rows and students, and how
/// it ended. A refused batch keeps its row errors as JSON so the error report can be downloaded later. Campus data: it has
/// the school and the campus (SEC-AUTHZ-03). Rows are kept, never deleted, so the history stays complete. The file itself
/// and the cell values are not kept.
/// </summary>
public class StudentImportBatch : BaseAuditableEntity, ITenantOwned
{
    private StudentImportBatch()
    {
        // For EF Core.
    }

    public static StudentImportBatch Record(
        int schoolId,
        int campusId,
        int totalRows,
        int importedCount,
        int errorCount,
        StudentImportOutcome outcome,
        string? errorReport)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegative(totalRows);
        ArgumentOutOfRangeException.ThrowIfNegative(importedCount);
        ArgumentOutOfRangeException.ThrowIfNegative(errorCount);
        if (!Enum.IsDefined(outcome))
        {
            throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Unknown student import outcome.");
        }

        return new StudentImportBatch
        {
            SchoolId = schoolId,
            CampusId = campusId,
            TotalRows = totalRows,
            ImportedCount = importedCount,
            ErrorCount = errorCount,
            Outcome = outcome,
            ErrorReport = errorReport,
        };
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int TotalRows { get; private set; }

    public int ImportedCount { get; private set; }

    public int ErrorCount { get; private set; }

    public StudentImportOutcome Outcome { get; private set; }

    /// <summary>The row errors of a refused batch as JSON; <c>null</c> when every student was imported.</summary>
    public string? ErrorReport { get; private set; }
}
