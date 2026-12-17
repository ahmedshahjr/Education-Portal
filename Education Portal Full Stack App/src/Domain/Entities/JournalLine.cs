using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>One line of a journal entry: an amount on a ledger account, as a debit or a credit (EDP-45).</summary>
public class JournalLine : BaseEntity, ITenantOwned
{
    private JournalLine()
    {
        // For EF Core.
    }

    public static JournalLine Create(int schoolId, int ledgerAccountId, decimal debit, decimal credit, int position)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ledgerAccountId);
        ArgumentOutOfRangeException.ThrowIfNegative(debit);
        ArgumentOutOfRangeException.ThrowIfNegative(credit);
        ArgumentOutOfRangeException.ThrowIfNegative(position);

        return new JournalLine { SchoolId = schoolId, LedgerAccountId = ledgerAccountId, Debit = debit, Credit = credit, Position = position };
    }

    public int SchoolId { get; private set; }

    public int JournalEntryId { get; private set; }

    public int LedgerAccountId { get; private set; }

    public decimal Debit { get; private set; }

    public decimal Credit { get; private set; }

    /// <summary>The line's place in its entry, from 0.</summary>
    public int Position { get; private set; }
}
