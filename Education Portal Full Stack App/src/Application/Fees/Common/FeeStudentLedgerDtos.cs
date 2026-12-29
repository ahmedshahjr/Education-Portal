namespace EducationPortal.Application.Fees.Common;

/// <summary>The kinds of ledger line, by name. Shown on the screen with their own labels.</summary>
public static class FeeLedgerKinds
{
    public const string Invoice = "Invoice";
    public const string Receipt = "Receipt";
    public const string Reversal = "Reversal";
}

/// <summary>
/// One line of a student's fee ledger. An invoice is a debit, a receipt and a reversal reduce the balance. The running balance is
/// what the student owes after this line.
/// </summary>
public sealed record FeeLedgerEntryDto(DateOnly Date, string Kind, string Reference, decimal Debit, decimal Credit, decimal RunningBalance);

/// <summary>
/// A student's fee ledger for the campuses the user may see: invoices, receipts and reversals in date order with the running
/// balance. Identified by the admission number only, the same as the aging report (no name or guardian details).
/// </summary>
public sealed record FeeStudentLedgerDto(Guid StudentId, string? StudentNumber, IReadOnlyList<FeeLedgerEntryDto> Entries, decimal Balance, string? CurrencyCode, int CurrencyDecimals);
