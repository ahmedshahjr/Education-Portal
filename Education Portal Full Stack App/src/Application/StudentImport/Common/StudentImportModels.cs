namespace EducationPortal.Application.StudentImport.Common;

/// <summary>One problem found in a row: the sheet row, the column header it is about and the message.</summary>
public sealed record StudentImportRowError(int RowNumber, string Column, string Message);

/// <summary>The result of checking a file without saving it. Commit is allowed only when <see cref="Errors"/> is empty.</summary>
public sealed record StudentImportPreviewDto(int TotalRows, int ValidRows, IReadOnlyList<StudentImportRowError> Errors);

/// <summary>The result of a commit: how many students were created and the batch id the audit log refers to.</summary>
/// <summary>The result of a committed import: how many students were created, how many were linked to an existing
/// household of a sibling, and how many initial enrolments were made (EDP-32, step 3).</summary>
public sealed record StudentImportCommitDto(Guid BatchId, int ImportedCount, int HouseholdsLinked, int EnrolmentsCreated);
