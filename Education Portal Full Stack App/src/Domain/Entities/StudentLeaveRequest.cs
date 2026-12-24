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
    public const int DecisionRemarksMaxLength = 500;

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

    /// <summary>The staff member who decided the request. Empty while it is pending.</summary>
    public int? DecidedByUserDetailsId { get; private set; }

    /// <summary>When the request was decided, in UTC. Empty while it is pending.</summary>
    public DateTimeOffset? DecidedAt { get; private set; }

    /// <summary>The reviewer's remark, if any.</summary>
    public string? DecisionRemarks { get; private set; }

    /// <summary>Withdraws a pending request. Only the parent who sent it may cancel, and only before the Principal decides.</summary>
    public void Cancel(int requestedByUserDetailsId)
    {
        if (requestedByUserDetailsId != RequestedByUserDetailsId)
        {
            throw new InvalidOperationException("Only the parent who sent the leave request can cancel it.");
        }

        if (Status != LeaveStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending leave request can be cancelled.");
        }

        Status = LeaveStatus.Cancelled;
    }

    /// <summary>Approves a pending request. A decided request cannot be decided again.</summary>
    public void Approve(int decidedByUserDetailsId, DateTimeOffset decidedAt, string? remarks) =>
        Decide(LeaveStatus.Approved, decidedByUserDetailsId, decidedAt, remarks);

    /// <summary>Rejects a pending request. A decided request cannot be decided again.</summary>
    public void Reject(int decidedByUserDetailsId, DateTimeOffset decidedAt, string? remarks) =>
        Decide(LeaveStatus.Rejected, decidedByUserDetailsId, decidedAt, remarks);

    private void Decide(LeaveStatus status, int decidedByUserDetailsId, DateTimeOffset decidedAt, string? remarks)
    {
        if (Status != LeaveStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending leave request can be decided.");
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(decidedByUserDetailsId);
        if (decidedAt.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("The decision time must be in UTC.", nameof(decidedAt));
        }

        var trimmed = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed?.Length ?? 0, DecisionRemarksMaxLength, nameof(remarks));

        Status = status;
        DecidedByUserDetailsId = decidedByUserDetailsId;
        DecidedAt = decidedAt;
        DecisionRemarks = trimmed;
    }
}
