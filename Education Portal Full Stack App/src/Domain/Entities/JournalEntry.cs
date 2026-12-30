using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A balanced voucher of double-entry bookkeeping (EDP-45). Once posted it is never edited or deleted: a correction is a
/// reversing entry that points at it (<see cref="ReversesId"/>). Every entry has a required campus.
/// </summary>
public class JournalEntry : BaseAuditableEntity, ITenantOwned
{
    public const int NarrationMaxLength = 250;
    public const int ReasonMaxLength = 500;
    public const int NumberMaxLength = 20;

    private readonly List<JournalLine> _lines = [];

    private JournalEntry()
    {
        // For EF Core.
        Number = string.Empty;
        Narration = string.Empty;
    }

    /// <summary>Posts a balanced entry: at least two lines, each with a debit or a credit (never both, never zero), and the debits equal the credits.</summary>
    public static JournalEntry Post(
        int schoolId,
        int campusId,
        VoucherType type,
        string number,
        DateOnly entryDate,
        string narration,
        JournalSource source,
        IReadOnlyList<(int LedgerAccountId, decimal Debit, decimal Credit)> lines,
        int? reversesId = null,
        string? reversalReason = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentException.ThrowIfNullOrWhiteSpace(number);
        ArgumentException.ThrowIfNullOrWhiteSpace(narration);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(narration.Trim().Length, NarrationMaxLength, nameof(narration));
        ArgumentOutOfRangeException.ThrowIfLessThan(lines.Count, 2);

        var entry = new JournalEntry
        {
            SchoolId = schoolId,
            CampusId = campusId,
            Type = type,
            Number = number,
            EntryDate = entryDate,
            Narration = narration.Trim(),
            Source = source,
            Status = JournalStatus.Posted,
            ReversesId = reversesId,
            ReversalReason = reversalReason,
        };

        var position = 0;
        foreach (var (accountId, debit, credit) in lines)
        {
            // Exactly one side, and a positive amount on it.
            if ((debit > 0) == (credit > 0))
            {
                throw new ArgumentException("Each line needs a debit or a credit, and only one of them.", nameof(lines));
            }

            entry._lines.Add(JournalLine.Create(schoolId, accountId, debit, credit, position++));
        }

        if (entry.TotalDebit != entry.TotalCredit)
        {
            throw new ArgumentException("The debits and credits of a voucher must be equal.", nameof(lines));
        }

        entry.Amount = entry.TotalDebit;
        return entry;
    }

    public int SchoolId { get; private set; }

    /// <summary>The campus the voucher belongs to. Required (ADR-027 style campus scoping).</summary>
    public int CampusId { get; private set; }

    public VoucherType Type { get; private set; }

    /// <summary>The voucher number, for example <c>JV-2026-0001</c>, unique within the school.</summary>
    public string Number { get; private set; }

    public DateOnly EntryDate { get; private set; }

    public string Narration { get; private set; }

    public JournalSource Source { get; private set; }

    public JournalStatus Status { get; private set; }

    /// <summary>The total of the debits, equal to the credits. Stored so lists need no join.</summary>
    public decimal Amount { get; private set; }

    /// <summary>The entry this one reverses, or <c>null</c> for an ordinary entry.</summary>
    public int? ReversesId { get; private set; }

    public string? ReversalReason { get; private set; }

    /// <summary>The account that approved the voucher, or <c>null</c> while nobody has (EDP-90).</summary>
    public string? ApprovedBy { get; private set; }

    public DateTimeOffset? ApprovedAt { get; private set; }

    public IReadOnlyList<JournalLine> Lines => _lines;

    public decimal TotalDebit => _lines.Sum(l => l.Debit);

    public decimal TotalCredit => _lines.Sum(l => l.Credit);

    /// <summary>
    /// Records that a second person checked the voucher (EDP-90). Approval is a sign-off: the voucher was already posted and
    /// the books do not change. A voucher is approved once, never by the account that posted it, and not after a reversal.
    /// </summary>
    public void Approve(string approvedBy, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(approvedBy);

        if (Status != JournalStatus.Posted || ApprovedAt is not null)
        {
            throw new InvalidOperationException("Only a posted voucher that is not yet approved can be approved.");
        }

        if (approvedBy == CreatedBy)
        {
            throw new InvalidOperationException("The person who posted a voucher cannot approve it.");
        }

        ApprovedBy = approvedBy;
        ApprovedAt = at;
    }

    /// <summary>Marks the entry as reversed by a later entry. Only a posted entry can be reversed.</summary>
    public void MarkReversed()
    {
        if (Status != JournalStatus.Posted)
        {
            throw new InvalidOperationException("Only a posted entry can be reversed.");
        }

        Status = JournalStatus.Reversed;
    }
}
