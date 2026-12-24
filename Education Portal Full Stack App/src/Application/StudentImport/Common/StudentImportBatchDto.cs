using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.StudentImport.Common;

/// <summary>One commit of a student import in the history (EDP-32). It names the campus by its public id, never a person.</summary>
public sealed record StudentImportBatchDto(
    Guid BatchId,
    Guid CampusId,
    DateTimeOffset ImportedAt,
    int TotalRows,
    int ImportedCount,
    int ErrorCount,
    StudentImportOutcome Outcome,
    string? UploadedBy);
