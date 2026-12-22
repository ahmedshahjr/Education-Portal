using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A payment taken at a campus during an outage that was also paid online for the same invoice (the table
/// <c>DualPaymentConflicts</c>, EDP-69). Both receipts are kept. The invoice takes only what it still owed, and the excess is
/// credited to <c>2150 Advance fee credit</c> by the journal entry it points at. Append-only: the accountant's resolution is
/// a later feature, so a conflict never changes here.
/// </summary>
public class DualPaymentConflict : BaseAuditableEntity, ITenantOwned
{
    private DualPaymentConflict()
    {
        // For EF Core.
    }

    public static DualPaymentConflict Raise(
        int schoolId,
        int campusId,
        int feeInvoiceId,
        int feeReceiptId,
        int journalEntryId,
        decimal excessAmount,
        DateTimeOffset detectedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(feeInvoiceId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(feeReceiptId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(journalEntryId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(excessAmount);

        return new DualPaymentConflict
        {
            SchoolId = schoolId,
            CampusId = campusId,
            FeeInvoiceId = feeInvoiceId,
            FeeReceiptId = feeReceiptId,
            JournalEntryId = journalEntryId,
            ExcessAmount = excessAmount,
            DetectedAt = detectedAt.ToUniversalTime(),
        };
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int FeeInvoiceId { get; private set; }

    /// <summary>The counter receipt that came in from the campus. It is kept as it was received.</summary>
    public int FeeReceiptId { get; private set; }

    /// <summary>The journal entry that credits the excess to <c>2150 Advance fee credit</c>.</summary>
    public int JournalEntryId { get; private set; }

    public decimal ExcessAmount { get; private set; }

    public DateTimeOffset DetectedAt { get; private set; }
}
