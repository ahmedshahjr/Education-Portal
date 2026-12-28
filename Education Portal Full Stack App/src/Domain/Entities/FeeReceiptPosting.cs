using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The general ledger outbox for counter receipts (EDP-42, the table <c>FeeReceiptPostings</c>). Taking a payment writes one row
/// in the same save as the receipt. The ledger job then posts the cash receipt journal entry and links it here, in one save, so
/// a receipt is posted exactly once. A failed row keeps its reason and is retried. A reversed receipt's entry is reversed by its own job step.
/// </summary>
public class FeeReceiptPosting : BaseAuditableEntity, ITenantOwned
{
    public const int ErrorMaxLength = 200;

    private FeeReceiptPosting()
    {
        // For EF Core.
    }

    /// <summary>Queues the cash receipt for a counter payment. The amount is the receipt's amount.</summary>
    public static FeeReceiptPosting Queue(FeeReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        return new FeeReceiptPosting
        {
            SchoolId = receipt.SchoolId,
            CampusId = receipt.CampusId,
            Receipt = receipt,
            Amount = receipt.Amount,
            Status = FeePostingStatus.Pending,
        };
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int FeeReceiptId { get; private set; }

    public FeeReceipt Receipt { get; private set; } = null!;

    public decimal Amount { get; private set; }

    public FeePostingStatus Status { get; private set; }

    public int Attempts { get; private set; }

    public string? LastError { get; private set; }

    public int? JournalEntryId { get; private set; }

    public JournalEntry? JournalEntry { get; private set; }

    /// <summary>Marks the receipt posted with its journal entry.</summary>
    public void MarkPosted(JournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Status = FeePostingStatus.Posted;
        JournalEntry = entry;
        LastError = null;
    }

    /// <summary>Records a failed attempt with its reason. The reason never holds personal data.</summary>
    public void MarkFailed(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        Status = FeePostingStatus.Failed;
        Attempts++;
        LastError = reason.Length <= ErrorMaxLength ? reason : reason[..ErrorMaxLength];
    }
}
