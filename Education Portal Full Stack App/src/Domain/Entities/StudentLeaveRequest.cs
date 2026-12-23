using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A leave request for a student, sent by one of the student's parents (EDP-65). It is recorded on the student's campus so
/// campus rules apply, and starts pending. Owned by the school and covered by the tenant query filter (SEC-AUTHZ-03). A
/// request is never hard-deleted (audit).
/// </summary>
public class StudentLeaveRequest : BaseAuditableEntity, ITenantOwned
{
    public const int ReasonMaxLength = 500;

    private StudentLeaveRequest()
    {
        // For EF Core.
        Reason = string.Empty;
    }

    private StudentLeaveRequest(int schoolId, int campusId, int studentUserDetailsId, int requestedByUserDetailsId, DateOnly startDate, DateOnly endDate, string reason)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        StudentUserDetailsId = studentUserDetailsId;
        RequestedByUserDetailsId = requestedByUserDetailsId;
        StartDate = startDate;
        EndDate = endDate;
        Reason = reason;
        Status = LeaveStatus.Pending;
    }

    /// <summary>Creates a pending leave request. Every id must be a saved row, the end day is not before the start day, and the reason is 1 to 500 characters.</summary>
    public static StudentLeaveRequest Create(
        int schoolId,
        int campusId,
        int studentUserDetailsId,
        int requestedByUserDetailsId,
        DateOnly startDate,
        DateOnly endDate,
        string reason)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(requestedByUserDetailsId);

        if (endDate < startDate)
        {
            throw new ArgumentOutOfRangeException(nameof(endDate), endDate, "The leave must end on or after its start day.");
        }

        var trimmed = reason.Trim();
        if (trimmed.Length == 0)
        {
            throw new ArgumentException("A leave needs a reason.", nameof(reason));
        }

        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, ReasonMaxLength, nameof(reason));

        return new StudentLeaveRequest(schoolId, campusId, studentUserDetailsId, requestedByUserDetailsId, startDate, endDate, trimmed);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int StudentUserDetailsId { get; private set; }

    /// <summary>The parent who sent the request.</summary>
    public int RequestedByUserDetailsId { get; private set; }

    public DateOnly StartDate { get; private set; }

    public DateOnly EndDate { get; private set; }

    public string Reason { get; private set; }

    public LeaveStatus Status { get; private set; }
}
