using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.CountryPacks.Common;

/// <summary>
/// The country pack a school is bound to (EDP-27): its code, name and version, and the identity documents the pack asks
/// for, in the order the forms show them.
/// </summary>
public record SchoolCountryPackDto(string Code, string Name, int Version, IReadOnlyList<IdentityDocumentType> IdentityDocuments);
