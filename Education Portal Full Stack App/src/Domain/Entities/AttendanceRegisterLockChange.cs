using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One lock or unlock of a saved daily register (the table <c>AttendanceRegisterLockChanges</c>, EDP-34). An unlock keeps the
/// mandatory reason; a lock keeps no reason. Entries are append-only: they are never edited or deleted.
/// </summary>
public class AttendanceRegisterLockChange : BaseEntity, ITenantOwned
{
    public const int ReasonMaxLength = 500;

    private AttendanceRegisterLockChange()
    {
        // For EF Core.
    }

    private AttendanceRegisterLockChange(
        int schoolId,
        int campusId,
        int registerId,
        bool locked,
        string? reason,
        int? changedByUserDetailsId,
        DateTimeOffset changedAt)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        RegisterId = registerId;
        Locked = locked;
        Reason = reason;
        ChangedByUserDetailsId = changedByUserDetailsId;
        ChangedAt = changedAt;
    }

    /// <summary>Records a lock. No reason is kept.</summary>
    public static AttendanceRegisterLockChange RecordLock(int schoolId, int campusId, int registerId, int? changedByUserDetailsId, DateTimeOffset changedAt)
        => Create(schoolId, campusId, registerId, locked: true, reason: null, changedByUserDetailsId, changedAt);

    /// <summary>Records an unlock. The reason is required and is stored trimmed.</summary>
    public static AttendanceRegisterLockChange RecordUnlock(int schoolId, int campusId, int registerId, string? reason, int? changedByUserDetailsId, DateTimeOffset changedAt)
    {
        var trimmed = reason?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > ReasonMaxLength)
        {
            throw new ArgumentOutOfRangeException(nameof(reason));
        }

        return Create(schoolId, campusId, registerId, locked: false, reason: trimmed, changedByUserDetailsId, changedAt);
    }

    private static AttendanceRegisterLockChange Create(int schoolId, int campusId, int registerId, bool locked, string? reason, int? changedByUserDetailsId, DateTimeOffset changedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(registerId);
        return new AttendanceRegisterLockChange(schoolId, campusId, registerId, locked, reason, changedByUserDetailsId, changedAt);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int RegisterId { get; private set; }

    /// <summary>True for a lock, false for an unlock.</summary>
    public bool Locked { get; private set; }

    /// <summary>The reason of an unlock; null for a lock.</summary>
    public string? Reason { get; private set; }

    /// <summary>The person who made the change, or null when an administrator without a person record made it.</summary>
    public int? ChangedByUserDetailsId { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }
}
