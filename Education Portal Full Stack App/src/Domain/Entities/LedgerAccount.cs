using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// An account in a school's chart of accounts (EDP-44). Accounts form a tree of at most <see cref="MaxTier"/> tiers: the
/// tier 1 accounts are the five roots (1000 Assets to 5000 Expenses), and every child is one tier below its parent. Only
/// leaf accounts (no children) take postings; the journal use cases check that (EDP-45). System control accounts can
/// never be deleted or deactivated.
/// </summary>
public class LedgerAccount : BaseAuditableEntity, ITenantOwned
{
    public const int MaxTier = 4;
    public const int CodeMinLength = 4;
    public const int CodeMaxLength = 8;
    public const int NameMaxLength = 100;

    private LedgerAccount()
    {
        // For EF Core.
        Code = string.Empty;
        Name = string.Empty;
    }

    public static LedgerAccount Create(int schoolId, int? parentId, int tier, string code, string name, AccountType type, bool isSystemControl)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfLessThan(tier, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(tier, MaxTier);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Trim().Length, NameMaxLength, nameof(name));

        return new LedgerAccount
        {
            SchoolId = schoolId,
            ParentId = parentId,
            Tier = tier,
            Code = code,
            Name = name.Trim(),
            Type = type,
            IsSystemControl = isSystemControl,
            IsActive = true,
        };
    }

    public int SchoolId { get; private set; }

    /// <summary>The parent account, or <c>null</c> for a tier 1 root.</summary>
    public int? ParentId { get; private set; }

    /// <summary>The account's place in the tree, from 1 (root) to <see cref="MaxTier"/>.</summary>
    public int Tier { get; private set; }

    /// <summary>The account number, digits only, unique within the school.</summary>
    public string Code { get; private set; }

    public string Name { get; private set; }

    public AccountType Type { get; private set; }

    /// <summary>A protected account the platform seeds (for example Cash or Student Fees Receivable). It cannot be deleted or deactivated.</summary>
    public bool IsSystemControl { get; private set; }

    /// <summary>An inactive account takes no new postings. Reactivating it restores its history.</summary>
    public bool IsActive { get; private set; }

    public void Rename(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Trim().Length, NameMaxLength, nameof(name));
        Name = name.Trim();
    }

    /// <summary>Turns the account on or off. A system control account stays active.</summary>
    public void SetActive(bool isActive)
    {
        if (!isActive && IsSystemControl)
        {
            throw new InvalidOperationException("A system control account cannot be deactivated.");
        }

        IsActive = isActive;
    }
}
