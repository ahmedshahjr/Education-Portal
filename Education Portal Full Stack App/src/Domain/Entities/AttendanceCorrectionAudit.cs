using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One change of a saved mark after the register was first saved (the table <c>AttendanceCorrectionAudits</c>, EDP-34). It keeps
/// the old and new status, the mandatory reason and who changed it. Entries are append-only: they are never edited or deleted.
/// </summary>
public class AttendanceCorrectionAudit : BaseEntity, ITenantOwned
{
    public const int ReasonMaxLength = 500;

    private AttendanceCorrectionAudit()
    {
        // For EF Core.
    }

    private AttendanceCorrectionAudit(
        int schoolId,
        int campusId,
        int registerId,
        int studentUserDetailsId,
        AttendanceStatus oldStatus,
        AttendanceStatus newStatus,
        string reason,
        int? changedByUserDetailsId,
        DateTimeOffset changedAt)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        RegisterId = registerId;
        StudentUserDetailsId = studentUserDetailsId;
        OldStatus = oldStatus;
        NewStatus = newStatus;
        Reason = reason;
        ChangedByUserDetailsId = changedByUserDetailsId;
        ChangedAt = changedAt;
    }

    /// <summary>Records a status change. The reason is required and is stored trimmed.</summary>
    public static AttendanceCorrectionAudit Record(
        int schoolId,
        int campusId,
        int registerId,
        int studentUserDetailsId,
        AttendanceStatus oldStatus,
        AttendanceStatus newStatus,
        string? reason,
        int? changedByUserDetailsId,
        DateTimeOffset changedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(registerId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);
        if (!Enum.IsDefined(oldStatus) || !Enum.IsDefined(newStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(newStatus));
        }

        var trimmed = reason?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > ReasonMaxLength)
        {
            throw new ArgumentOutOfRangeException(nameof(reason));
        }

        return new AttendanceCorrectionAudit(schoolId, campusId, registerId, studentUserDetailsId, oldStatus, newStatus, trimmed, changedByUserDetailsId, changedAt);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int RegisterId { get; private set; }

    public int StudentUserDetailsId { get; private set; }

    public AttendanceStatus OldStatus { get; private set; }

    public AttendanceStatus NewStatus { get; private set; }

    public string Reason { get; private set; } = string.Empty;

    /// <summary>The person who made the change, or null when an administrator without a person record made it.</summary>
    public int? ChangedByUserDetailsId { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }
}
