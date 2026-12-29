using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Common;

/// <summary>The statements the accounting reports can show (EDP-47).</summary>
public enum FinancialStatementKind
{
    TrialBalance = 1,
    ProfitAndLoss = 2,
    BalanceSheet = 3,
}

/// <summary>
/// One account's row in a statement. Debit and Credit are the totals of posted lines in the period; Balance is the
/// account's natural balance (debit minus credit for assets and expenses, credit minus debit for the others).
/// ComparativeBalance is the same balance for the same dates one year earlier. A group row is a parent account adding up
/// the accounts under it; totals leave it out.
/// </summary>
public sealed record FinancialStatementRowDto(
    Guid AccountId,
    string Code,
    string Name,
    AccountType Type,
    int Tier,
    decimal Debit,
    decimal Credit,
    decimal Balance,
    decimal ComparativeBalance,
    bool IsGroup);

/// <summary>
/// A statement. TotalDebit and TotalCredit add up the account rows. Balanced is set for the trial balance (debits equal credits)
/// and for the balance sheet (assets equal liabilities plus equity and profit); it is null for the profit and loss.
/// </summary>
public sealed record FinancialStatementDto(
    FinancialStatementKind Kind,
    DateOnly From,
    DateOnly To,
    IReadOnlyList<FinancialStatementRowDto> Rows,
    decimal TotalDebit,
    decimal TotalCredit,
    decimal? NetProfit,
    decimal? TotalAssets,
    decimal? TotalLiabilitiesAndEquity,
    bool? Balanced);

/// <summary>One posted line of an account, with the voucher it belongs to and the running balance after it.</summary>
public sealed record AccountLedgerRowDto(
    Guid VoucherId,
    string VoucherNumber,
    DateOnly EntryDate,
    string Narration,
    decimal Debit,
    decimal Credit,
    decimal Balance,
    Guid CampusId);

/// <summary>An account's ledger for a period: the balance before the period, its lines, and the closing balance.</summary>
public sealed record AccountLedgerDto(
    Guid AccountId,
    string Code,
    string Name,
    AccountType Type,
    DateOnly From,
    DateOnly To,
    decimal OpeningBalance,
    IReadOnlyList<AccountLedgerRowDto> Rows,
    decimal ClosingBalance);
