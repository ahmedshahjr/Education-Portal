using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The hours of one shift on one campus (EDP-56), entered by the school. There are no default hours: a campus has a row only
/// for the shifts its school has set. An end before the start is an overnight shift. Owned by the school and covered by the
/// tenant query filter (SEC-AUTHZ-03).
/// </summary>
public class StaffShiftHours : BaseAuditableEntity, ITenantOwned
{
    private StaffShiftHours()
    {
        // For EF Core.
    }

    private StaffShiftHours(int schoolId, int campusId, ShiftRoster shift, TimeOnly startTime, TimeOnly endTime)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        Shift = shift;
        StartTime = startTime;
        EndTime = endTime;
    }

    /// <summary>Sets the hours of a shift on a campus. The start and the end cannot be the same time.</summary>
    public static StaffShiftHours Set(int schoolId, int campusId, ShiftRoster shift, TimeOnly startTime, TimeOnly endTime)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        if (!Enum.IsDefined(shift))
        {
            throw new ArgumentOutOfRangeException(nameof(shift), shift, "Unknown shift.");
        }

        if (startTime == endTime)
        {
            throw new ArgumentOutOfRangeException(nameof(endTime), endTime, "A shift cannot start and end at the same time.");
        }

        return new StaffShiftHours(schoolId, campusId, shift, startTime, endTime);
    }

    /// <summary>Changes the hours of a shift already set on the campus.</summary>
    public void Change(TimeOnly startTime, TimeOnly endTime)
    {
        if (startTime == endTime)
        {
            throw new ArgumentOutOfRangeException(nameof(endTime), endTime, "A shift cannot start and end at the same time.");
        }

        StartTime = startTime;
        EndTime = endTime;
    }

    /// <summary>
    /// True when a check-in is after the shift starts. There is no grace period. For an overnight shift the check-in after
    /// midnight is early in the shift, so it is not late (EDP-56).
    /// </summary>
    public bool IsLate(TimeOnly checkIn) => checkIn > StartTime;

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public ShiftRoster Shift { get; private set; }

    public TimeOnly StartTime { get; private set; }

    public TimeOnly EndTime { get; private set; }
}
