using System.Text.RegularExpressions;
using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A kind of fee a school charges, such as tuition, admission, lab or uniform (the table <c>FeeHeads</c>, EDP-39). It is
/// owned by the school and carries the tax classification that billing applies. The code is fixed once created; a fee head
/// is deactivated, never deleted, so the invoices that use it stay readable.
/// </summary>
public class FeeHead : BaseAuditableEntity, ITenantOwned
{
    public const int CodeMaxLength = 16;
    public const int NameMaxLength = 100;

    private static readonly Regex CodePattern = new("^[A-Z0-9_]{2,16}$", RegexOptions.CultureInvariant);

    private FeeHead()
    {
        // For EF Core.
        Code = string.Empty;
        Name = string.Empty;
    }

    /// <summary>Creates an active fee head. The code is trimmed and upper-cased: 2 to 16 letters, digits or underscores.</summary>
    public static FeeHead Create(int schoolId, string code, string name, FeeTaxClassification taxClassification)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        var normalised = code.Trim().ToUpperInvariant();
        if (!CodePattern.IsMatch(normalised))
        {
            throw new ArgumentException("A fee head code is 2 to 16 letters, digits or underscores.", nameof(code));
        }

        var feeHead = new FeeHead { SchoolId = schoolId, Code = normalised, IsActive = true };
        feeHead.Change(name, taxClassification);
        return feeHead;
    }

    public int SchoolId { get; private set; }

    /// <summary>Unique within the school, for example <c>TUITION</c>. Never changed.</summary>
    public string Code { get; private set; }

    public string Name { get; private set; }

    public FeeTaxClassification TaxClassification { get; private set; }

    /// <summary>An inactive fee head takes no new schedules. It stays in place for old invoices.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Changes the name and the tax classification. Used by invoices issued later only.</summary>
    public void Change(string name, FeeTaxClassification taxClassification)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Trim().Length > NameMaxLength)
        {
            throw new ArgumentException($"A fee head name is at most {NameMaxLength} characters.", nameof(name));
        }

        if (!Enum.IsDefined(taxClassification))
        {
            throw new ArgumentOutOfRangeException(nameof(taxClassification));
        }

        Name = name.Trim();
        TaxClassification = taxClassification;
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    /// <summary>The ledger account that the fees under this head post to (EDP-39). Null means not linked yet.</summary>
    public int? LedgerAccountId { get; private set; }

    public LedgerAccount? LedgerAccount { get; private set; }

    /// <summary>Links the head to a ledger account of the same school, or clears the link when null.</summary>
    public void LinkLedgerAccount(int? ledgerAccountId)
    {
        if (ledgerAccountId is { } id)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        }

        LedgerAccountId = ledgerAccountId;
    }
}
