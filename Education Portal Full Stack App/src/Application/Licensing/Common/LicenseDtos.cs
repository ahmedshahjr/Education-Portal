using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Licensing.Common;

/// <summary>The licence state of a school, as the status panel and the restricted-mode banner read it.</summary>
public sealed record LicenseStatusDto(
    bool OfflineDeployment,
    LicenseStatus Status,
    bool IsRestricted,
    LicenseLeaseDto? Lease,
    DateTimeOffset? LastObservedUtc);

/// <summary>The lease in force. The signing key itself is never sent; only its id.</summary>
public sealed record LicenseLeaseDto(
    long SequenceNumber,
    string KeyId,
    string? CountryPackCode,
    IReadOnlyList<ModuleCode> EntitledModules,
    DateTimeOffset IssuedUtc,
    DateTimeOffset ExpiresUtc);
