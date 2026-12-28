namespace EducationPortal.Domain.Enums;

/// <summary>
/// The status HR records for a staff member on a day (EDP-56). The numbers are fixed; never reuse one.
/// </summary>
public enum StaffAttendanceStatus
{
    /// <summary>Present for the full shift.</summary>
    Present = 1,

    /// <summary>Absent without leave.</summary>
    Absent = 2,

    /// <summary>Present but arrived after the shift start.</summary>
    Late = 3,

    /// <summary>Present for half of the shift.</summary>
    HalfDay = 4,

    /// <summary>On approved leave for the day (EDP-57 links leave to this status).</summary>
    OnLeave = 5,
}
