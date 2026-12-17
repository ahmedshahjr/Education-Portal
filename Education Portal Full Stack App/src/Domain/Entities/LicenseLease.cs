using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One signed ES256 licence lease (EDP-21) uploaded for an offline school. Append-only: a lease is never edited or deleted,
/// so the sequence number cannot be reset. The newest lease (highest sequence number) is the one in force.
/// </summary>
public class LicenseLease : BaseAuditableEntity, ITenantOwned
{
    public const int KeyIdMaxLength = 64;
    public const int CountryPackCodeMaxLength = 16;
    public const int EntitledModulesMaxLength = 1000;

    private LicenseLease()
    {
        // For EF Core.
        KeyId = string.Empty;
        EntitledModules = string.Empty;
    }

    public static LicenseLease Create(
        int schoolId,
        long sequenceNumber,
        string keyId,
        Guid tenantPublicId,
        string? countryPackCode,
        IReadOnlyList<ModuleCode> entitledModules,
        DateTimeOffset issuedUtc,
        DateTimeOffset expiresUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequenceNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(keyId);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyId.Length, KeyIdMaxLength, nameof(keyId));
        if (expiresUtc <= issuedUtc)
        {
            throw new ArgumentException("A lease expires after it is issued.", nameof(expiresUtc));
        }

        return new LicenseLease
        {
            SchoolId = schoolId,
            SequenceNumber = sequenceNumber,
            KeyId = keyId,
            TenantPublicId = tenantPublicId,
            CountryPackCode = countryPackCode,
            EntitledModules = string.Join(',', entitledModules.Select(m => m.ToString())),
            IssuedUtc = issuedUtc,
            ExpiresUtc = expiresUtc,
        };
    }

    public int SchoolId { get; private set; }

    /// <summary>Strictly increasing per school. A lease with a sequence number not above the stored one is refused.</summary>
    public long SequenceNumber { get; private set; }

    /// <summary>The pinned verification key the signature was checked against.</summary>
    public string KeyId { get; private set; }

    /// <summary>The school's public id the lease was issued for (blocks cross-tenant replay).</summary>
    public Guid TenantPublicId { get; private set; }

    public string? CountryPackCode { get; private set; }

    /// <summary>The module codes the lease entitles, as the comma-separated names of <see cref="ModuleCode"/>.</summary>
    public string EntitledModules { get; private set; }

    public DateTimeOffset IssuedUtc { get; private set; }

    public DateTimeOffset ExpiresUtc { get; private set; }

    /// <summary>The module codes the lease entitles.</summary>
    public IReadOnlyList<ModuleCode> Modules =>
        EntitledModules.Length == 0
            ? []
            : EntitledModules.Split(',').Select(Enum.Parse<ModuleCode>).ToList();
}
