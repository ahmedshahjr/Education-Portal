using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The fees outbox for the general ledger (EDP-46, the table <c>FeePostings</c>). Bulk billing writes one row per invoice in the
/// same save as the invoice. The ledger job then posts the balanced journal entry and links it here, in one save, so a fee is
/// posted exactly once. A failed row keeps its reason and is retried. Only receivable recognition is queued so far; receipts
/// and reversals will add their own rows when EDP-42 lands.
/// </summary>
public class FeePosting : BaseAuditableEntity, ITenantOwned
{
    public const int ErrorMaxLength = 200;

    private FeePosting()
    {
        // For EF Core.
    }

    /// <summary>Queues the receivable for an issued invoice. The amount is the invoice's net total.</summary>
    public static FeePosting Queue(FeeInvoice invoice)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        return new FeePosting
        {
            SchoolId = invoice.SchoolId,
            CampusId = invoice.CampusId,
            Invoice = invoice,
            Amount = invoice.Net,
            TaxAmount = invoice.Tax,
            Status = FeePostingStatus.Pending,
        };
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int FeeInvoiceId { get; private set; }

    public FeeInvoice Invoice { get; private set; } = null!;

    public decimal Amount { get; private set; }

    /// <summary>The part of <see cref="Amount"/> that is tax, owed to the tax authority and not income.</summary>
    public decimal TaxAmount { get; private set; }

    public FeePostingStatus Status { get; private set; }

    public int Attempts { get; private set; }

    public string? LastError { get; private set; }

    public int? JournalEntryId { get; private set; }

    public JournalEntry? JournalEntry { get; private set; }

    /// <summary>Marks the posting done. A zero invoice has nothing to post, so it passes <c>null</c>.</summary>
    public void MarkPosted(JournalEntry? entry)
    {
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
