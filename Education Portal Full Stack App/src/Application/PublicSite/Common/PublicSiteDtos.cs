using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.PublicSite.Common;

/// <summary>
/// What a visitor sees of a school's published page. Only what the school published is here: the text, its campuses,
/// curricula, facilities and open class offerings. Drafts, staff, students and anything unpublished are never included.
/// </summary>
public sealed record PublicSiteDto(
    string SchoolName,
    string Tagline,
    string About,
    int? EstablishedYear,
    SchoolGenderPolicy GenderPolicy,
    string? VisitingHours,
    string? VirtualTourUrl,
    IReadOnlyList<PublicCampusDto> Campuses,
    IReadOnlyList<CurriculumKind> Curricula,
    IReadOnlyList<PublicFacilityDto> Facilities,
    IReadOnlyList<PublicClassOfferingDto> ClassOfferings);

/// <summary>A campus on the public page. <see cref="Id"/> is the campus's public id, which the enquiry form sends back.</summary>
public sealed record PublicCampusDto(Guid Id, string Name, string? Address, string? Website);

/// <summary>A facility on the public page with its note.</summary>
public sealed record PublicFacilityDto(FacilityKind Kind, string? Description);

/// <summary>
/// A class that takes or may take students. <see cref="MonthlyFee"/> is set only when the school chose to show fees;
/// otherwise it is <c>null</c>.
/// </summary>
public sealed record PublicClassOfferingDto(
    Guid Id,
    Guid CampusId,
    ClassLevel Level,
    string AcademicYear,
    AdmissionStatus Status,
    decimal? MonthlyFee,
    string CurrencyCode);
