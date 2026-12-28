using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One boarder's presence in the nightly roll call of a hostel room (Hostel module, table <c>hostel.HostelRollCallEntries</c>, EDP-72).
/// One row per open bed per day: a bed is marked once a day, and the row is never changed or deleted, so the roll call stays as it was
/// recorded. Access and retention are limited by EDP-89 (children's data).
/// </summary>
public class HostelRollCallEntry : BaseAuditableEntity, ITenantOwned
{
    private HostelRollCallEntry()
    {
        // For EF Core.
    }

    private HostelRollCallEntry(int schoolId, int campusId, int roomId, int allocationId, int studentUserDetailsId, DateOnly rollCallDate, bool present, DateTimeOffset recordedAt)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        RoomId = roomId;
        AllocationId = allocationId;
        StudentUserDetailsId = studentUserDetailsId;
        RollCallDate = rollCallDate;
        Present = present;
        RecordedAt = recordedAt;
    }

    /// <summary>Records one boarder's presence for the day. Every id must be set.</summary>
    public static HostelRollCallEntry Create(int schoolId, int campusId, int roomId, int allocationId, int studentUserDetailsId, DateOnly rollCallDate, bool present, DateTimeOffset recordedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(roomId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(allocationId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);

        return new HostelRollCallEntry(schoolId, campusId, roomId, allocationId, studentUserDetailsId, rollCallDate, present, recordedAt);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int RoomId { get; private set; }

    public int AllocationId { get; private set; }

    public int StudentUserDetailsId { get; private set; }

    public DateOnly RollCallDate { get; private set; }

    public bool Present { get; private set; }

    public DateTimeOffset RecordedAt { get; private set; }
}
