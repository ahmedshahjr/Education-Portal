namespace EducationPortal.Domain.Enums;

/// <summary>
/// Where a lesson stands on a day when its teacher is on approved leave (EDP-60). <c>Uncovered</c> is never stored: it is the
/// state of an approved-leave lesson with no active substitute. The numbers are fixed; never reuse one.
/// </summary>
public enum SubstitutionStatus
{
    /// <summary>The teacher is on approved leave and no substitute covers the lesson that day.</summary>
    Uncovered = 1,

    /// <summary>A substitute covers the lesson that day.</summary>
    Covered = 2,

    /// <summary>The substitution was cancelled; it is kept for the record.</summary>
    Cancelled = 3,
}
