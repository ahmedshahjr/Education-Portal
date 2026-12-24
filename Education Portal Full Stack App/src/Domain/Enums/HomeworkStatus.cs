namespace EducationPortal.Domain.Enums;

/// <summary>
/// Where one homework stands for the student (EDP-64). Derived from the student's own submission and the due date, and sent
/// over the API by name. Not stored, so it has no lookup table. Never change or reuse a number.
/// </summary>
public enum HomeworkStatus
{
    /// <summary>Not handed in, and not yet due.</summary>
    Pending = 1,

    /// <summary>Not handed in after the due date, or after the teacher closed the homework.</summary>
    Overdue = 2,

    /// <summary>Handed in, not yet marked.</summary>
    Submitted = 3,

    /// <summary>Marked by the teacher.</summary>
    Graded = 4,
}
