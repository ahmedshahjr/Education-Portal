using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.CountryPacks.Common;

/// <summary>One clearance a country pack requires; an empty track or department means every one.</summary>
public record ClearanceRequirementDto(Guid Id, ClearanceType Type, StaffTrack? Track, NonTeachingDepartment? Department);
