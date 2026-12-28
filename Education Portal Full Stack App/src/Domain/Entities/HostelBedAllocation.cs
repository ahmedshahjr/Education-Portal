using EducationPortal.Domain.Common;

using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One bed a student holds in a hostel room (Hostel module, table <c>hostel.HostelBedAllocations</c>, EDP-72). The allocation is
/// open while <see cref="EndedOn"/> is null. A student has at most one open allocation (a filtered unique index), and a transfer
/// closes the old record and opens a new one, so the history of beds is kept. Rows are never deleted.
/// </summary>
public class HostelBedAllocation : BaseAuditableEntity, ITenantOwned
{
    private HostelBedAllocation()
    {
        // For EF Core.
    }

    private HostelBedAllocation(int schoolId, int campusId, int roomId, int studentUserDetailsId, DateOnly startedOn)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        RoomId = roomId;
        StudentUserDetailsId = studentUserDetailsId;
        StartedOn = startedOn;
    }

    public static HostelBedAllocation Start(int schoolId, int campusId, int roomId, int studentUserDetailsId, DateOnly startedOn)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(roomId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);

        return new HostelBedAllocation(schoolId, campusId, roomId, studentUserDetailsId, startedOn);
    }

    /// <summary>Closes the bed on the given day. A bed closes once, and not before it started.</summary>
    public void End(DateOnly endedOn, HostelBedEndReason reason)
    {
        if (EndedOn is not null)
        {
            throw new InvalidOperationException("The bed allocation is already closed.");
        }

        if (endedOn < StartedOn)
        {
            throw new ArgumentOutOfRangeException(nameof(endedOn), "A bed cannot close before it started.");
        }

        EndedOn = endedOn;
        EndReason = reason;
    }

    public bool IsActive => EndedOn is null;

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int RoomId { get; private set; }

    public int StudentUserDetailsId { get; private set; }

    public DateOnly StartedOn { get; private set; }

    public DateOnly? EndedOn { get; private set; }

    /// <summary>Why the bed ended. Null while the bed is open, and for beds that ended before the reason was recorded.</summary>
    public HostelBedEndReason? EndReason { get; private set; }
}
