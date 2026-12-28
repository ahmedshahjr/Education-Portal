using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The daily register of one section on one day (the table <c>AttendanceRegisters</c>, EDP-33). One register per section and date.
/// Registers saved before the change to sections keep their course and have no section where no section could be matched to them.
/// Registers are never hard-deleted; a later correction is an audited change (EDP-34).
/// </summary>
public class AttendanceRegister : BaseAuditableEntity, ITenantOwned
{
    private AttendanceRegister()
    {
        // For EF Core.
    }

    private AttendanceRegister(int schoolId, int campusId, int sectionId, DateOnly date, int? markedByUserDetailsId)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        SectionId = sectionId;
        Date = date;
        MarkedByUserDetailsId = markedByUserDetailsId;
    }

    /// <summary>Creates a register for a section. <paramref name="markedByUserDetailsId"/> is null when the saver has no person record (an administrator).</summary>
    public static AttendanceRegister Create(int schoolId, int campusId, int sectionId, DateOnly date, int? markedByUserDetailsId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sectionId);
        if (markedByUserDetailsId is { } markedBy)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(markedBy);
        }

        return new AttendanceRegister(schoolId, campusId, sectionId, date, markedByUserDetailsId);
    }

    /// <summary>Locks the register against further edits by teachers (EDP-34), set by a principal with the Approve right.</summary>
    public void Lock(int? lockedByUserDetailsId, DateTimeOffset at)
    {
        if (lockedByUserDetailsId is { } by)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(by);
        }

        IsLocked = true;
        LockedAt = at;
        LockedByUserDetailsId = lockedByUserDetailsId;
    }

    /// <summary>Unlocks the register so it can be corrected again (EDP-34).</summary>
    public void Unlock()
    {
        IsLocked = false;
        LockedAt = null;
        LockedByUserDetailsId = null;
    }

    /// <summary>Records who last saved the register.</summary>
    public void MarkedBy(int? userDetailsId)
    {
        if (userDetailsId is { } markedBy)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(markedBy);
        }

        MarkedByUserDetailsId = userDetailsId;
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    /// <summary>The section the register was taken for. Null only for a register saved before sections, with no section to match it to.</summary>
    public int? SectionId { get; private set; }

    /// <summary>The course of a register saved before sections (legacy, read only). Null for every register saved since.</summary>
    public int? CourseId { get; private set; }

    public DateOnly Date { get; private set; }

    /// <summary>The teacher who last saved the register, or null when an administrator without a person record saved it.</summary>
    public int? MarkedByUserDetailsId { get; private set; }

    /// <summary>True while a principal has locked the register: no teacher can save it (EDP-34).</summary>
    public bool IsLocked { get; private set; }

    public DateTimeOffset? LockedAt { get; private set; }

    /// <summary>The principal who locked the register, or null when an administrator without a person record did.</summary>
    public int? LockedByUserDetailsId { get; private set; }
}
