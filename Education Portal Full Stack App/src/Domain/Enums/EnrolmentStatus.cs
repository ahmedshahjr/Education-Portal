namespace EducationPortal.Domain.Enums;

/// <summary>
/// Where an enrolment stands in the school year (EDP-38). <see cref="Graduated"/> is terminal and never reverts to
/// <see cref="Active"/>. Stored as its number and sent over the API by name (ENG-ENUM-01..03): never change or reuse a number.
/// </summary>
public enum EnrolmentStatus
{
    Active = 1,

    /// <summary>The student moved on to the next class (or repeated it) at a year-end promotion.</summary>
    Completed = 2,

    /// <summary>The student finished the final class at a year-end promotion.</summary>
    Graduated = 3,

    /// <summary>Closed when the student moves to another class offering in the same year; the new enrolment points back to this one.</summary>
    Transferred = 4,
}
