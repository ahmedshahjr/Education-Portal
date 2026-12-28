using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// An absence alert queued for a guardian of a student who was marked Absent on a day (the table <c>AttendanceAbsenceAlerts</c>,
/// EDP-33). It is queued only for guardians with academic notices on. One alert per student, guardian and day, so saving the
/// register again does not send a second one. Delivery (SMS, WhatsApp) is EDP-13.
/// </summary>
public class AttendanceAbsenceAlert : BaseAuditableEntity, ITenantOwned
{
    private AttendanceAbsenceAlert()
    {
        // For EF Core.
    }

    private AttendanceAbsenceAlert(int schoolId, int campusId, int studentUserDetailsId, int guardianUserDetailsId, DateOnly date)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        StudentUserDetailsId = studentUserDetailsId;
        GuardianUserDetailsId = guardianUserDetailsId;
        Date = date;
    }

    public static AttendanceAbsenceAlert Queue(int schoolId, int campusId, int studentUserDetailsId, int guardianUserDetailsId, DateOnly date)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(guardianUserDetailsId);

        return new AttendanceAbsenceAlert(schoolId, campusId, studentUserDetailsId, guardianUserDetailsId, date);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int StudentUserDetailsId { get; private set; }

    public int GuardianUserDetailsId { get; private set; }

    public DateOnly Date { get; private set; }
}
