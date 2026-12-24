using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A staff member's leave request (EDP-57), recorded on a campus so campus access applies. It starts pending and the
/// Principal approves or rejects it once. Owned by the school and covered by the tenant query filter (SEC-AUTHZ-03).
/// Leave is never hard-deleted.
/// </summary>
public class LeaveApplication : BaseAuditableEntity, ITenantOwned
{
    public const int ReasonMaxLength = 500;
    public const int DecisionRemarksMaxLength = 500;

    private LeaveApplication()
    {
        // For EF Core.
        Reason = string.Empty;
    }

    private LeaveApplication(int schoolId, int campusId, int userDetailsId, LeaveType type, DateOnly startDate, DateOnly endDate, int billableDays)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        UserDetailsId = userDetailsId;
        Type = type;
        StartDate = startDate;
        EndDate = endDate;
        BillableDays = billableDays;
        Status = LeaveStatus.Pending;
        Reason = string.Empty;
    }

    /// <summary>Creates a pending leave request. The billable days are counted by the caller from the calendar.</summary>
    public static LeaveApplication Apply(
        int schoolId,
        int campusId,
        int userDetailsId,
        LeaveType type,
        DateOnly startDate,
        DateOnly endDate,
        int billableDays,
        string reason)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userDetailsId);
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown leave type.");
        }

        if (endDate < startDate)
        {
            throw new ArgumentOutOfRangeException(nameof(endDate), endDate, "The leave must end on or after its start day.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(billableDays);

        var trimmed = reason.Trim();
        if (trimmed.Length == 0)
        {
            throw new ArgumentException("A leave needs a reason.", nameof(reason));
        }

        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, ReasonMaxLength, nameof(reason));

        var application = new LeaveApplication(schoolId, campusId, userDetailsId, type, startDate, endDate, billableDays);
        application.Reason = trimmed;
        return application;
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int UserDetailsId { get; private set; }

    public LeaveType Type { get; private set; }

    public DateOnly StartDate { get; private set; }

    public DateOnly EndDate { get; private set; }

    /// <summary>The leave days after the weekend and holiday rules were applied (see <c>LeaveDayCounter</c>).</summary>
    public int BillableDays { get; private set; }

    public string Reason { get; private set; }

    public LeaveStatus Status { get; private set; }

    public string? DecisionRemarks { get; private set; }

    /// <summary>Why an approved leave was cancelled (EDP-57). Null until it is cancelled.</summary>
    public string? CancellationReason { get; private set; }

    /// <summary>The billable days that are beyond the staff member's paid balance when the leave is approved (EDP-57).</summary>
    public int UnpaidDays { get; private set; }

    /// <summary>The account that approved or rejected the request. Null while it is pending.</summary>
    public string? DecidedBy { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    /// <summary>The account that cancelled the leave. Null unless it is cancelled.</summary>
    public string? CancelledBy { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    /// <summary>
    /// Approves a pending request. A decided request cannot be decided again. <paramref name="unpaidDays"/> is the part of the
    /// billable days the paid balance does not cover; the caller works it out from the allowance.
    /// </summary>
    public void Approve(string? remarks, int unpaidDays, string decidedBy, DateTimeOffset decidedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(unpaidDays);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(unpaidDays, BillableDays, nameof(unpaidDays));
        Decide(LeaveStatus.Approved, remarks, decidedBy, decidedAt);
        UnpaidDays = unpaidDays;
    }

    /// <summary>Rejects a pending request. A decided request cannot be decided again.</summary>
    public void Reject(string? remarks, string decidedBy, DateTimeOffset decidedAt) => Decide(LeaveStatus.Rejected, remarks, decidedBy, decidedAt);

    /// <summary>Cancels an approved leave with a reason (EDP-57). The record and its days stay; nothing is deleted.</summary>
    public void Cancel(string reason, string cancelledBy, DateTimeOffset cancelledAt)
    {
        if (Status != LeaveStatus.Approved)
        {
            throw new InvalidOperationException("Only an approved leave can be cancelled.");
        }

        var trimmed = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (trimmed is null)
        {
            throw new ArgumentException("A reason is needed to cancel a leave.", nameof(reason));
        }

        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, DecisionRemarksMaxLength, nameof(reason));
        Status = LeaveStatus.Cancelled;
        CancellationReason = trimmed;
        CancelledBy = cancelledBy;
        CancelledAt = cancelledAt;
    }

    private void Decide(LeaveStatus status, string? remarks, string decidedBy, DateTimeOffset decidedAt)
    {
        if (Status != LeaveStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending leave request can be decided.");
        }

        var trimmed = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed?.Length ?? 0, DecisionRemarksMaxLength, nameof(remarks));
        Status = status;
        DecisionRemarks = trimmed;
        DecidedBy = decidedBy;
        DecidedAt = decidedAt;
    }
}
