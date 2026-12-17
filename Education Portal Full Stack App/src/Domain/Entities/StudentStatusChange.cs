using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One change of a student's status (the table <c>StudentStatusChanges</c>), append-only history (SEC-LOG-03). The
/// audit fields say who made the change and when. Owned by the school and covered by the tenant query filter.
/// </summary>
public class StudentStatusChange : BaseAuditableEntity, ITenantOwned
{
    public const int ReasonMaxLength = 500;

    private StudentStatusChange()
    {
        // For EF Core.
        Reason = string.Empty;
    }

    private StudentStatusChange(int schoolId, int studentUserDetailsId, StudentStatus from, StudentStatus to, string reason, DateOnly effectiveDate)
    {
        SchoolId = schoolId;
        StudentUserDetailsId = studentUserDetailsId;
        From = from;
        To = to;
        Reason = reason;
        EffectiveDate = effectiveDate;
    }

    public static StudentStatusChange Create(int schoolId, int studentUserDetailsId, StudentStatus from, StudentStatus to, string reason, DateOnly effectiveDate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        return new StudentStatusChange(schoolId, studentUserDetailsId, from, to, reason.Trim(), effectiveDate);
    }

    public int SchoolId { get; private set; }

    public int StudentUserDetailsId { get; private set; }

    public StudentStatus From { get; private set; }

    public StudentStatus To { get; private set; }

    public string Reason { get; private set; }

    public DateOnly EffectiveDate { get; private set; }
}
