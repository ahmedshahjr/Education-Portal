using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The daily register of one course (a section) on one day (the table <c>AttendanceRegisters</c>, EDP-33). One register per
/// course and date. Registers are never hard-deleted; a later correction is an audited change (EDP-34).
/// </summary>
public class AttendanceRegister : BaseAuditableEntity, ITenantOwned
{
    private AttendanceRegister()
    {
        // For EF Core.
    }

    private AttendanceRegister(int schoolId, int campusId, int courseId, DateOnly date, int? markedByUserDetailsId)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        CourseId = courseId;
        Date = date;
        MarkedByUserDetailsId = markedByUserDetailsId;
    }

    /// <summary>Creates a register. <paramref name="markedByUserDetailsId"/> is null when the saver has no person record (an administrator).</summary>
    public static AttendanceRegister Create(int schoolId, int campusId, int courseId, DateOnly date, int? markedByUserDetailsId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(courseId);
        if (markedByUserDetailsId is { } markedBy)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(markedBy);
        }

        return new AttendanceRegister(schoolId, campusId, courseId, date, markedByUserDetailsId);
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

    public int CourseId { get; private set; }

    public DateOnly Date { get; private set; }

    /// <summary>The teacher who last saved the register, or null when an administrator without a person record saved it.</summary>
    public int? MarkedByUserDetailsId { get; private set; }
}
