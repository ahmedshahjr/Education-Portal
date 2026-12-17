namespace EducationPortal.Application.StudentImport.Common;

/// <summary>One problem found in a row: the sheet row, the column header it is about and the message.</summary>
public sealed record StudentImportRowError(int RowNumber, string Column, string Message);

/// <summary>The result of checking a file without saving it. Commit is allowed only when <see cref="Errors"/> is empty.</summary>
public sealed record StudentImportPreviewDto(int TotalRows, int ValidRows, IReadOnlyList<StudentImportRowError> Errors);

/// <summary>The result of a commit: how many students were created and the batch id the audit log refers to.</summary>
public sealed record StudentImportCommitDto(Guid BatchId, int ImportedCount);
