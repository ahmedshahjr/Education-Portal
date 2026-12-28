using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Common;

/// <summary>The checks a new account must pass against its parent and the chart's other accounts.</summary>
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
