using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A request to change a staff member's monthly salary (EDP-52), with owner dual control: the person who requests it
/// (<see cref="BaseAuditableEntity.CreatedBy"/>) can never approve it. One request may be pending per staff member. Owned
/// by the school and recorded on the staff member's campus, so campus access applies (SEC-AUTHZ-03).
/// </summary>
public class StaffSalaryChange : BaseAuditableEntity, ITenantOwned
{
    public const int MaxAmount = 10_000_000;

    private StaffSalaryChange()
    {
        // For EF Core.
    }

    private StaffSalaryChange(int schoolId, int campusId, int staffProfileId, decimal amount)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        StaffProfileId = staffProfileId;
        Amount = amount;
        Status = SalaryChangeStatus.Pending;
    }

    /// <summary>Records a request for a new monthly salary. The amount must be above zero and at most <see cref="MaxAmount"/>.</summary>
    public static StaffSalaryChange Request(int schoolId, int campusId, int staffProfileId, decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(staffProfileId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(amount, (decimal)MaxAmount, nameof(amount));
        return new StaffSalaryChange(schoolId, campusId, staffProfileId, decimal.Round(amount, 2));
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    /// <summary>The staff profile whose salary changes.</summary>
    public int StaffProfileId { get; private set; }

    /// <summary>The requested monthly salary.</summary>
    public decimal Amount { get; private set; }

    public SalaryChangeStatus Status { get; private set; }

    /// <summary>The user who approved or rejected the request. Never the requester.</summary>
    public string? DecidedBy { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    /// <summary>Approves the request. Only a pending request can be decided, and only by someone other than the requester.</summary>
    public void Approve(string deciderUserId, DateTimeOffset decidedAt)
    {
        Decide(SalaryChangeStatus.Approved, deciderUserId, decidedAt);
    }

    /// <summary>Rejects the request. Only a pending request can be decided, and only by someone other than the requester.</summary>
    public void Reject(string deciderUserId, DateTimeOffset decidedAt)
    {
        Decide(SalaryChangeStatus.Rejected, deciderUserId, decidedAt);
    }

    private void Decide(SalaryChangeStatus outcome, string deciderUserId, DateTimeOffset decidedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deciderUserId);
        if (Status != SalaryChangeStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending salary change can be decided.");
        }

        if (string.Equals(deciderUserId, CreatedBy, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The person who requested a salary change cannot decide it.");
        }

        Status = outcome;
        DecidedBy = deciderUserId;
        DecidedAt = decidedAt;
    }
}
