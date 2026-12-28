using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One student's status in one daily register (the table <c>AttendanceMarks</c>, EDP-33). A student is marked once per
/// register. The remarks are optional.
/// </summary>
public class AttendanceMark : BaseAuditableEntity, ITenantOwned
{
    public const int RemarksMaxLength = 500;

    private AttendanceMark()
    {
        // For EF Core.
    }

    private AttendanceMark(int schoolId, int registerId, int studentUserDetailsId, AttendanceStatus status, string? remarks)
    {
        SchoolId = schoolId;
        RegisterId = registerId;
        StudentUserDetailsId = studentUserDetailsId;
        Status = status;
        Remarks = remarks;
    }

    public static AttendanceMark Create(int schoolId, int registerId, int studentUserDetailsId, AttendanceStatus status, string? remarks)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(registerId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        return new AttendanceMark(schoolId, registerId, studentUserDetailsId, status, Normalize(remarks));
    }

    /// <summary>Changes the status and remarks of a saved mark, with the same checks as <see cref="Create"/>.</summary>
    public void Change(AttendanceStatus status, string? remarks)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        Status = status;
        Remarks = Normalize(remarks);
    }

    private static string? Normalize(string? remarks)
    {
        var trimmed = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
        if (trimmed is not null && trimmed.Length > RemarksMaxLength)
        {
            throw new ArgumentOutOfRangeException(nameof(remarks));
        }

        return trimmed;
    }

    public int SchoolId { get; private set; }

    public int RegisterId { get; private set; }

    public int StudentUserDetailsId { get; private set; }

    public AttendanceStatus Status { get; private set; }

    public string? Remarks { get; private set; }
}
