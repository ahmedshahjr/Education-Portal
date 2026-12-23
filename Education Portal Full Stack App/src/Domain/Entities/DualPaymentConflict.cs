using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A payment taken at a campus during an outage that was also paid online for the same invoice (the table
/// <c>DualPaymentConflicts</c>, EDP-69). Both receipts are kept. The invoice takes only what it still owed, and the excess is
/// credited to <c>2150 Advance fee credit</c> by the journal entry it points at. The accountant closes it once, with
/// <see cref="Resolve"/>: the resolution is recorded, but no receipt, journal entry or balance changes.
/// </summary>
public class DualPaymentConflict : BaseAuditableEntity, ITenantOwned
{
    public const int ResolutionReasonMaxLength = 500;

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

    /// <summary>How the accountant closed the conflict. Null while it is open.</summary>
    public ConflictResolution? Resolution { get; private set; }

    /// <summary>The accountant's reason, required for every resolution. Null while the conflict is open.</summary>
    public string? ResolutionReason { get; private set; }

    public DateTimeOffset? ResolvedAt { get; private set; }

    public bool IsResolved => Resolution is not null;

    /// <summary>Closes an open conflict once. The reason is kept with the conflict; the money is not touched.</summary>
    public void Resolve(ConflictResolution resolution, string reason, DateTimeOffset resolvedAt)
    {
        if (!Enum.IsDefined(resolution))
        {
            throw new ArgumentOutOfRangeException(nameof(resolution), resolution, "Not a resolution.");
        }

        if (IsResolved)
        {
            throw new InvalidOperationException("The conflict is already resolved.");
        }

        var trimmed = reason?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > ResolutionReasonMaxLength)
        {
            throw new ArgumentException($"A resolution needs a reason of at most {ResolutionReasonMaxLength} characters.", nameof(reason));
        }

        Resolution = resolution;
        ResolutionReason = trimmed;
        ResolvedAt = resolvedAt.ToUniversalTime();
    }
}
