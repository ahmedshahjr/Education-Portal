using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A payout the bank or a payment gateway reports as paid out to the school (EDP-47). The bank and gateway reconciliation
/// compares these with the payouts booked out of the bank and gateway clearing account. A payout is recorded once and never
/// edited or deleted: a wrong one is corrected by a new record only after the statement says so.
/// </summary>
public class BankPayout : BaseAuditableEntity, ITenantOwned
{
    public const int ReferenceMinLength = 1;
    public const int ReferenceMaxLength = 60;

    private BankPayout()
    {
        // For EF Core.
        Reference = string.Empty;
    }

    public static BankPayout Record(int schoolId, int campusId, string reference, DateOnly paidOn, decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(reference.Trim().Length, ReferenceMaxLength, nameof(reference));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        return new BankPayout
        {
            SchoolId = schoolId,
            CampusId = campusId,
            Reference = reference.Trim(),
            PaidOn = paidOn,
            Amount = amount,
        };
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    /// <summary>The payout reference on the bank or gateway statement. Unique within the school.</summary>
    public string Reference { get; private set; }

    /// <summary>The day the payout reached the school's bank account.</summary>
    public DateOnly PaidOn { get; private set; }

    public decimal Amount { get; private set; }
}
