namespace EducationPortal.Domain.Enums;

/// <summary>
/// How a student stood in a daily register (EDP-33). Stored as its number and sent over the API by name (ENG-ENUM-01..03):
/// never change or reuse a number, and never rename a member.
/// </summary>
public enum AttendanceStatus
{
    Present = 1,
    Absent = 2,
    Late = 3,
    Excused = 4,
    HalfDay = 5,
}
