using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The exit of a staff member with the 3-department clearance (EDP-54, the table <c>ExitClearances</c>): Library, Inventory and
/// Loans must each clear before the principal completes the exit. The exit belongs to a campus (<see cref="CampusId"/>) and is
/// owned by the school (<see cref="SchoolId"/>), covered by the tenant query filter (SEC-AUTHZ-03). A completed exit is kept
/// as the audit trail and is never changed.
/// </summary>
public class ExitClearance : BaseAuditableEntity, ITenantOwned
{
    public const int ReasonMaxLength = 500;

    public const int RemarksMaxLength = 500;

    private ExitClearance()
    {
        // For EF Core.
        Reason = string.Empty;
    }

    private ExitClearance(int schoolId, int campusId, int staffUserDetailsId, ExitType type, DateOnly exitDate, string reason)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        StaffUserDetailsId = staffUserDetailsId;
        Type = type;
        ExitDate = exitDate;
        Reason = reason;
    }

    /// <summary>Opens the clearance of a staff member. Every id must be a saved row and the reason is required, up to 500 characters.</summary>
    public static ExitClearance Start(int schoolId, int campusId, int staffUserDetailsId, ExitType type, DateOnly exitDate, string reason)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(staffUserDetailsId);
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        var trimmed = reason.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, ReasonMaxLength, nameof(reason));

        return new ExitClearance(schoolId, campusId, staffUserDetailsId, type, exitDate, trimmed);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int StaffUserDetailsId { get; private set; }

    public ExitType Type { get; private set; }

    public DateOnly ExitDate { get; private set; }

    /// <summary>Why the person leaves. Required.</summary>
    public string Reason { get; private set; }

    public DateTimeOffset? LibraryClearedAt { get; private set; }

    public string? LibraryRemarks { get; private set; }

    public DateTimeOffset? InventoryClearedAt { get; private set; }

    public string? InventoryRemarks { get; private set; }

    public DateTimeOffset? LoansClearedAt { get; private set; }

    public string? LoansRemarks { get; private set; }

    /// <summary>When the principal completed the exit. Set once; a completed exit is final.</summary>
    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>Whether every department has cleared.</summary>
    public bool AllDepartmentsCleared =>
        LibraryClearedAt is not null && InventoryClearedAt is not null && LoansClearedAt is not null;

    /// <summary>In progress, cleared (all departments signed off) or completed.</summary>
    public ExitClearanceStatus Status =>
        CompletedAt is not null ? ExitClearanceStatus.Completed
        : AllDepartmentsCleared ? ExitClearanceStatus.Cleared
        : ExitClearanceStatus.InProgress;

    /// <summary>The time a department cleared, or <c>null</c> while it has not.</summary>
    public DateTimeOffset? ClearedAt(ExitDepartment department) => department switch
    {
        ExitDepartment.Library => LibraryClearedAt,
        ExitDepartment.Inventory => InventoryClearedAt,
        ExitDepartment.Loans => LoansClearedAt,
        _ => throw new ArgumentOutOfRangeException(nameof(department)),
    };

    /// <summary>The remarks of a department's sign-off, when it gave any.</summary>
    public string? RemarksOf(ExitDepartment department) => department switch
    {
        ExitDepartment.Library => LibraryRemarks,
        ExitDepartment.Inventory => InventoryRemarks,
        ExitDepartment.Loans => LoansRemarks,
        _ => throw new ArgumentOutOfRangeException(nameof(department)),
    };

    /// <summary>Signs off a department. Refused once the exit is completed. Blank remarks are stored as <c>null</c>.</summary>
    public void Clear(ExitDepartment department, string? remarks, DateTimeOffset clearedAt)
    {
        if (CompletedAt is not null)
        {
            throw new InvalidOperationException("A completed exit cannot be changed.");
        }

        var trimmed = remarks?.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed?.Length ?? 0, RemarksMaxLength, nameof(remarks));
        var note = string.IsNullOrEmpty(trimmed) ? null : trimmed;

        switch (department)
        {
            case ExitDepartment.Library:
                LibraryClearedAt = clearedAt;
                LibraryRemarks = note;
                break;
            case ExitDepartment.Inventory:
                InventoryClearedAt = clearedAt;
                InventoryRemarks = note;
                break;
            case ExitDepartment.Loans:
                LoansClearedAt = clearedAt;
                LoansRemarks = note;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(department));
        }
    }

    /// <summary>The principal's sign-off. Only possible once every department has cleared, and only once.</summary>
    public void Complete(DateTimeOffset completedAt)
    {
        if (CompletedAt is not null)
        {
            throw new InvalidOperationException("This exit is already completed.");
        }

        if (!AllDepartmentsCleared)
        {
            throw new InvalidOperationException("All three departments must clear before the exit is completed.");
        }

        CompletedAt = completedAt;
    }
}
