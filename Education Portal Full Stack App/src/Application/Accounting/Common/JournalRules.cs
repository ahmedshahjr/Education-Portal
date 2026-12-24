using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Common;

/// <summary>The checks a voucher must pass before it is posted (EDP-45). The domain repeats the balance rule as a guard.</summary>
public static class JournalRules
{
    /// <summary>The prefix of a voucher number, by type.</summary>
    public static string PrefixOf(VoucherType type) => type switch
    {
        VoucherType.CashPayment => "CPV",
        VoucherType.CashReceipt => "CRV",
        VoucherType.BankPayment => "BPV",
        VoucherType.BankReceipt => "BRV",
        VoucherType.Journal => "JV",
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };

    /// <summary>Checks the lines' shape and totals. Throws the validation error the form shows.</summary>
    public static void EnsureLinesBalance(IReadOnlyList<JournalLineInput> lines)
    {
        if (lines.Count < 2)
        {
            throw CalendarRules.Invalid("Lines", ValidationMessages.JournalLinesRequired);
        }

        foreach (var line in lines)
        {
            if ((line.Debit > 0) == (line.Credit > 0) || line.Debit < 0 || line.Credit < 0)
            {
                throw CalendarRules.Invalid("Lines", ValidationMessages.JournalLineOneSide);
            }

            if (decimal.Round(line.Debit, 2) != line.Debit || decimal.Round(line.Credit, 2) != line.Credit)
            {
                throw CalendarRules.Invalid("Lines", ValidationMessages.JournalLineOneSide);
            }
        }

        if (lines.Sum(l => l.Debit) != lines.Sum(l => l.Credit))
        {
            throw CalendarRules.Invalid("Lines", ValidationMessages.JournalNotBalanced);
        }
    }

    /// <summary>
    /// Loads each line's account from the school's chart and refuses one that is inactive or has sub-accounts: only a
    /// posting leaf takes an entry.
    /// </summary>
    public static async Task<IReadOnlyDictionary<Guid, LedgerAccount>> ResolvePostingAccountsAsync(
        IApplicationDbContext context,
        int schoolId,
        IEnumerable<JournalLineInput> lines,
        CancellationToken cancellationToken)
    {
        var ids = lines.Select(l => l.AccountId).Distinct().ToList();
        var accounts = await context.LedgerAccounts
            .Where(a => a.SchoolId == schoolId && ids.Contains(a.PublicId))
            .ToListAsync(cancellationToken);

        foreach (var id in ids)
        {
            Guard.Against.NotFound(id, accounts.FirstOrDefault(a => a.PublicId == id));
        }

        var parentIds = await context.LedgerAccounts
            .Where(a => a.SchoolId == schoolId && a.ParentId != null)
            .Select(a => a.ParentId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (var account in accounts)
        {
            if (!account.IsActive || parentIds.Contains(account.Id))
            {
                throw CalendarRules.Invalid("Lines", ValidationMessages.JournalAccountNotPosting);
            }
        }

        return accounts.ToDictionary(a => a.PublicId);
    }

    /// <summary>The next number of a voucher type in a year, for example <c>JV-2026-0003</c>. The unique index refuses a clash.</summary>
    public static async Task<string> NextNumberAsync(
        IApplicationDbContext context,
        int schoolId,
        VoucherType type,
        int year,
        CancellationToken cancellationToken)
    {
        var prefix = $"{PrefixOf(type)}-{year.ToString(System.Globalization.CultureInfo.InvariantCulture)}-";
        var count = await context.JournalEntries.CountAsync(e => e.SchoolId == schoolId && e.Number.StartsWith(prefix), cancellationToken);
        return prefix + (count + 1).ToString("0000", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>How many numbers a posting tries before it gives up on a clash (two postings took the same number at once).</summary>
    public const int MaxNumberAttempts = 3;

    /// <summary>
    /// Saves a new entry with the next free number of its type and year (EDP-68 race fix). When another posting takes the same
    /// number between the count and the save, the rejected row is dropped and the next number is tried, up to
    /// <see cref="MaxNumberAttempts"/>. Any other save failure is rethrown for the caller to judge.
    /// </summary>
    public static async Task<JournalEntry> SaveWithFreshNumberAsync(
        IApplicationDbContext context,
        int schoolId,
        VoucherType type,
        int year,
        Func<string, JournalEntry> build,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            var number = await NextNumberAsync(context, schoolId, type, year, cancellationToken);
            var entry = build(number);
            context.JournalEntries.Add(entry);
            try
            {
                await context.SaveChangesAsync(cancellationToken);
                return entry;
            }
            catch (DbUpdateException)
            {
                var taken = attempt < MaxNumberAttempts
                    && await context.JournalEntries.AnyAsync(e => e.SchoolId == schoolId && e.Number == number, cancellationToken);
                if (!taken)
                {
                    throw;
                }

                context.JournalEntries.Remove(entry);
            }
        }
    }
}
