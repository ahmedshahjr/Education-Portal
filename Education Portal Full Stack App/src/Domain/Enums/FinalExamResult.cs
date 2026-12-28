namespace EducationPortal.Domain.Enums;

/// <summary>
/// A student's result across the approved exam papers of a class, shown on the year-end promotion screen (EDP-38).
/// </summary>
public enum FinalExamResult
{
    /// <summary>No paper of the class is approved yet, or an approved paper has no score for the student.</summary>
    Pending = 1,

    /// <summary>Every approved paper has a score at or above its passing marks.</summary>
    Pass = 2,

    /// <summary>At least one approved paper has a score below its passing marks.</summary>
    Fail = 3,
}
