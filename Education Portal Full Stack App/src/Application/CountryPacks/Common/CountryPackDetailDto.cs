using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.CountryPacks.Common;

/// <summary>
/// One country pack for the master portal's detail view (EDP-26, section 4): the list fields, the identity documents it asks
/// for and the regional terms it names. The tax, gateway and privacy sections have no data yet, so they are not sent and the
/// screen shows them as not configured.
/// </summary>
public record CountryPackDetailDto(
    string Code,
    string Name,
    int Version,
    bool IsActive,
    int BoundSchools,
    IReadOnlyList<IdentityDocumentType> IdentityDocuments,
    IReadOnlyList<CountryTerm> Terminology);
