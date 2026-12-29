using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Common;

/// <summary>
/// The standard chart a school starts with (EDP-44). Parents come before their children, so the seeding can look each
/// parent up by its number. The system control accounts are protected: they cannot be deleted or deactivated.
/// </summary>
public static class ChartOfAccountsDefaults
{
    public sealed record Entry(string Code, string Name, AccountType Type, string? ParentCode, bool IsSystemControl);

    public static IReadOnlyList<Entry> All { get; } =
    [
        new("1000", "Assets", AccountType.Asset, null, false),
        new("1100", "Current assets", AccountType.Asset, "1000", false),
        new("1101", "Cash", AccountType.Asset, "1100", true),
        new("1102", "Bank and gateway clearing", AccountType.Asset, "1100", true),
        new("1200", "Receivables", AccountType.Asset, "1000", false),
        new("1201", "Student fees receivable", AccountType.Asset, "1200", true),
        new("1301", "Staff loans receivable", AccountType.Asset, "1200", true),
        new("2000", "Liabilities", AccountType.Liability, null, false),
        new("2100", "Current liabilities", AccountType.Liability, "2000", false),
        new("2105", "VAT / output tax payable", AccountType.Liability, "2100", true),
        new("2110", "Salaries payable", AccountType.Liability, "2100", true),
        new("2120", "Statutory deductions payable", AccountType.Liability, "2100", true),
        new("2150", "Advance fee credit", AccountType.Liability, "2100", true),
        new("3000", "Equity", AccountType.Equity, null, false),
        // Not under 3000: a school may already post to 3000, and a child would turn it into a heading that takes no entries.
        new("3101", "Opening balance equity", AccountType.Equity, null, true),
        new("4000", "Income", AccountType.Income, null, false),
        new("4100", "Operating income", AccountType.Income, "4000", false),
        new("4101", "Tuition fee income", AccountType.Income, "4100", true),
        new("5000", "Expenses", AccountType.Expense, null, false),
        new("5100", "Operating expenses", AccountType.Expense, "5000", false),
        new("5101", "Salaries expense", AccountType.Expense, "5100", true),
    ];
}
