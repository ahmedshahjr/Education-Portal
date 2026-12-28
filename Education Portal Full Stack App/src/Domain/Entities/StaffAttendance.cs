using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One staff member's attendance on one day (EDP-56), recorded on a campus so campus access applies. A person holds at most
/// one row per day in the school (<c>SchoolId</c>, <c>UserDetailsId</c>, <c>Date</c>). Owned by the school and covered by the
/// tenant query filter (SEC-AUTHZ-03). Corrections are audited, never hard-deleted.
/// </summary>
public class StaffAttendance : BaseAuditableEntity, ITenantOwned
{
    public const int RemarksMaxLength = 200;

    private StaffAttendance()
    {
        // For EF Core.
    }

    private StaffAttendance(int schoolId, int campusId, int userDetailsId, DateOnly date, StaffAttendanceStatus status)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        UserDetailsId = userDetailsId;
        Date = date;
        Status = status;
    }

    /// <summary>
    /// Records a day's attendance. The date must not be after <paramref name="today"/> (no future marking), and the remarks
    /// are at most 200 characters.
    /// </summary>
    public static StaffAttendance Record(
        int schoolId,
        int campusId,
        int userDetailsId,
        DateOnly date,
        StaffAttendanceStatus status,
        DateOnly today,
        string? remarks)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userDetailsId);
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown attendance status.");
        }

        if (date > today)
        {
            throw new ArgumentOutOfRangeException(nameof(date), date, "Attendance cannot be marked for a future date.");
        }

        var attendance = new StaffAttendance(schoolId, campusId, userDetailsId, date, status);
        attendance.SetRemarks(remarks);
        return attendance;
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int UserDetailsId { get; private set; }

    public DateOnly Date { get; private set; }

    public StaffAttendanceStatus Status { get; private set; }

    public string? Remarks { get; private set; }

    /// <summary>The time the person checked in on the day, or null when they did not check in (EDP-56).</summary>
    public TimeOnly? CheckInTime { get; private set; }

    /// <summary>The time the person checked out on the day, or null when they did not check out (EDP-56).</summary>
    public TimeOnly? CheckOutTime { get; private set; }

    /// <summary>Marks a present day as late, after a check-in past the shift start (EDP-56). Other statuses are left as they are.</summary>
    public void MarkLateFromCheckIn()
    {
        if (Status == StaffAttendanceStatus.Present)
        {
            Status = StaffAttendanceStatus.Late;
        }
    }

    /// <summary>Records the check-in time of the day. A check-out already recorded must not come before it.</summary>
    public void RecordCheckIn(TimeOnly time)
    {
        if (CheckOutTime is { } checkOut && time > checkOut)
        {
            throw new ArgumentOutOfRangeException(nameof(time), time, "The check-in cannot be after the check-out.");
        }

        CheckInTime = time;
    }

    /// <summary>Records the check-out time of the day. It cannot come before the check-in.</summary>
    public void RecordCheckOut(TimeOnly time)
    {
        if (CheckInTime is { } checkIn && time < checkIn)
        {
            throw new ArgumentOutOfRangeException(nameof(time), time, "The check-out cannot be before the check-in.");
        }

        CheckOutTime = time;
    }

    /// <summary>Changes the status of a recorded day (an audited correction, EDP-56).</summary>
    public void ChangeStatus(StaffAttendanceStatus status, string? remarks)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown attendance status.");
        }

        Status = status;
        SetRemarks(remarks);
    }

    private void SetRemarks(string? remarks)
    {
        var trimmed = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed?.Length ?? 0, RemarksMaxLength, nameof(remarks));
        Remarks = trimmed;
    }
}
