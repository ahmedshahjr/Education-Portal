using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One custody period of a serialized asset (EDP-68, the table <c>AssetCustodyLogs</c>): who held it, from when, and until when.
/// A row is never deleted. While <see cref="ReturnedOn"/> is <c>null</c> the staff member still holds the asset, which blocks
/// their exit clearance. Stores ids and dates only, never personal details (privacy minimisation).
/// </summary>
public class AssetCustodyLog : BaseAuditableEntity, ITenantOwned
{
    public const int ConditionMaxLength = 200;

    private AssetCustodyLog()
    {
        // For EF Core.
    }

    private AssetCustodyLog(int schoolId, int campusId, int inventoryUnitId, int userDetailsId, DateOnly issuedOn, string issueCondition)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        InventoryUnitId = inventoryUnitId;
        UserDetailsId = userDetailsId;
        IssuedOn = issuedOn;
        IssueCondition = issueCondition;
    }

    /// <summary>Opens a custody period. The condition at handover is required, up to 200 characters.</summary>
    public static AssetCustodyLog Open(int schoolId, int campusId, int inventoryUnitId, int userDetailsId, DateOnly issuedOn, string issueCondition)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(inventoryUnitId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userDetailsId);
        ArgumentException.ThrowIfNullOrWhiteSpace(issueCondition);
        var condition = issueCondition.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(condition.Length, ConditionMaxLength, nameof(issueCondition));

        return new AssetCustodyLog(schoolId, campusId, inventoryUnitId, userDetailsId, issuedOn, condition);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int InventoryUnitId { get; private set; }

    public int UserDetailsId { get; private set; }

    public DateOnly IssuedOn { get; private set; }

    public string IssueCondition { get; private set; } = string.Empty;

    /// <summary>When the asset came back. <c>null</c> while the holder still has it.</summary>
    public DateOnly? ReturnedOn { get; private set; }

    public string? ReturnCondition { get; private set; }

    public bool IsOpen => ReturnedOn is null;

    /// <summary>Closes the period on return. Refused once closed; the return cannot be before the issue date.</summary>
    public void Close(DateOnly returnedOn, string? returnCondition)
    {
        if (ReturnedOn is not null)
        {
            throw new InvalidOperationException("A custody period is already closed.");
        }

        if (returnedOn < IssuedOn)
        {
            throw new ArgumentException("An asset cannot come back before it was issued.", nameof(returnedOn));
        }

        var condition = string.IsNullOrWhiteSpace(returnCondition) ? null : returnCondition.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(condition?.Length ?? 0, ConditionMaxLength, nameof(returnCondition));

        ReturnedOn = returnedOn;
        ReturnCondition = condition;
    }
}
