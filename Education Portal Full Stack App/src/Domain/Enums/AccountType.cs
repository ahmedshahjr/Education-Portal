namespace EducationPortal.Domain.Enums;

/// <summary>The kind of a ledger account in the chart of accounts (EDP-44). Stored as its number (ENG-ENUM-01..03).</summary>
public enum AccountType
{
    Asset = 1,
    Liability = 2,
    Equity = 3,
    Income = 4,
    Expense = 5,
}
