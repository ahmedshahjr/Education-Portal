using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Common;

/// <summary>The checks a change to the chart must pass against the account, its parent, the other accounts and what is posted.</summary>
public static class LedgerAccountRules
{
    /// <summary>The tier of a new account under <paramref name="parent"/>, or 1 for a root. Refuses a tier past the maximum.</summary>
    public static int TierUnder(LedgerAccount? parent)
    {
        if (parent is null)
        {
            return 1;
        }

        var tier = parent.Tier + 1;
        if (tier > LedgerAccount.MaxTier)
        {
            throw CalendarRules.Invalid("ParentId", ValidationMessages.AccountTierTooDeep);
        }

        return tier;
    }

    /// <summary>Refuses a sub-account whose type differs from its parent's: a branch of the tree keeps one type.</summary>
    public static void EnsureSameTypeAsParent(LedgerAccount? parent, AccountType type)
    {
        if (parent is not null && parent.Type != type)
        {
            throw CalendarRules.Invalid("Type", ValidationMessages.AccountTypeMismatch);
        }
    }

    /// <summary>Refuses an account number that the school's chart already uses.</summary>
    public static async Task EnsureCodeFreeAsync(IApplicationDbContext context, int schoolId, string code, CancellationToken cancellationToken)
    {
        if (await context.LedgerAccounts.AnyAsync(a => a.SchoolId == schoolId && a.Code == code, cancellationToken))
        {
            throw CalendarRules.Invalid("Code", ValidationMessages.AccountCodeTaken);
        }
    }

    /// <summary>
    /// Refuses a sub-account under an account that already has postings: the parent would stop being a leaf while still
    /// holding entries of its own.
    /// </summary>
    public static async Task EnsureNoPostingsAsync(IApplicationDbContext context, LedgerAccount? parent, CancellationToken cancellationToken)
    {
        if (parent is not null && await context.JournalLines.AnyAsync(l => l.SchoolId == parent.SchoolId && l.LedgerAccountId == parent.Id, cancellationToken))
        {
            throw CalendarRules.Invalid("ParentId", ValidationMessages.AccountWithPostingsNoSubAccount);
        }
    }

    /// <summary>Refuses to switch off an account that still holds a balance on any campus.</summary>
    public static async Task EnsureZeroBalanceAsync(IApplicationDbContext context, LedgerAccount account, CancellationToken cancellationToken)
    {
        var balance = await context.JournalLines
            .Where(l => l.SchoolId == account.SchoolId && l.LedgerAccountId == account.Id)
            .SumAsync(l => l.Debit - l.Credit, cancellationToken);
        if (balance != 0)
        {
            throw CalendarRules.Invalid("IsActive", ValidationMessages.AccountWithBalanceNotDeactivated);
        }
    }

    /// <summary>Loads the parent of a new account from the school's chart, or <c>null</c> when none was given.</summary>
    public static async Task<LedgerAccount?> ResolveParentAsync(IApplicationDbContext context, int schoolId, Guid? parentPublicId, CancellationToken cancellationToken)
    {
        if (parentPublicId is null)
        {
            return null;
        }

        var parent = await context.LedgerAccounts.FirstOrDefaultAsync(a => a.SchoolId == schoolId && a.PublicId == parentPublicId.Value, cancellationToken);
        Guard.Against.NotFound(parentPublicId.Value, parent);
        return parent;
    }
}
