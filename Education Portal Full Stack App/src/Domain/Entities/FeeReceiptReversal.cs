using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The reversal of one counter receipt (the table <c>FeeReceiptReversals</c>, EDP-42). Written once, by an approver other than
/// the collector, with a mandatory reason. A receipt is reversed at most once; the receipt itself is never edited.
/// </summary>
public class FeeReceiptReversal : BaseAuditableEntity, ITenantOwned
{
    public const int ReasonMaxLength = 500;
    public const int UserIdMaxLength = 450;

    private FeeReceiptReversal()
    {
        // For EF Core.
        Reason = string.Empty;
        ApprovedBy = string.Empty;
    }

    public static FeeReceiptReversal Create(int schoolId, int campusId, int feeReceiptId, int feeInvoiceId, decimal amount, string reason, string approvedBy)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(feeReceiptId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(feeInvoiceId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentException.ThrowIfNullOrWhiteSpace(approvedBy);
        if (reason.Trim().Length > ReasonMaxLength)
        {
            throw new ArgumentException($"A reason is at most {ReasonMaxLength} characters.", nameof(reason));
        }

        return new FeeReceiptReversal
        {
            SchoolId = schoolId,
            CampusId = campusId,
            FeeReceiptId = feeReceiptId,
            FeeInvoiceId = feeInvoiceId,
            Amount = amount,
            Reason = reason.Trim(),
            ApprovedBy = approvedBy,
        };
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int FeeReceiptId { get; private set; }

    public int FeeInvoiceId { get; private set; }

    public decimal Amount { get; private set; }

    public string Reason { get; private set; }

    /// <summary>The approver who reversed the receipt. Never the collector.</summary>
    public string ApprovedBy { get; private set; }
}
