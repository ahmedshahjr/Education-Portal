using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The audited record that the balance of a loan was repaid outside its schedule (EDP-58): an early settlement or a
/// deduction at the final exit. The instalments are never edited or deleted. Created only by <see cref="EmployeeLoan"/>,
/// once per loan. Owned by the school (SEC-AUTHZ-03).
/// </summary>
public class EmployeeLoanAdjustment : BaseAuditableEntity, ITenantOwned
{
    public const int NoteMaxLength = 500;

    private EmployeeLoanAdjustment()
    {
        // For EF Core.
        Note = string.Empty;
    }

    private EmployeeLoanAdjustment(int schoolId, EmployeeLoanAdjustmentType type, decimal amount, DateOnly settledOn, string note)
    {
        SchoolId = schoolId;
        Type = type;
        Amount = amount;
        SettledOn = settledOn;
        Note = note;
    }

    internal static EmployeeLoanAdjustment Create(int schoolId, EmployeeLoanAdjustmentType type, decimal amount, DateOnly settledOn, string note)
    {
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(note);
        var trimmed = note.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, NoteMaxLength, nameof(note));

        return new EmployeeLoanAdjustment(schoolId, type, amount, settledOn, trimmed);
    }

    public int SchoolId { get; private set; }

    public int LoanId { get; private set; }

    public EmployeeLoanAdjustmentType Type { get; private set; }

    /// <summary>The balance that was still to recover.</summary>
    public decimal Amount { get; private set; }

    public DateOnly SettledOn { get; private set; }

    /// <summary>How it was repaid, for example a receipt number. Required.</summary>
    public string Note { get; private set; }
}
