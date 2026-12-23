namespace EducationPortal.Application.CountryPacks.Common;

/// <summary>
/// A country pack as the master portal lists it: its code, name, version, whether it can be bound to a school (Active) and
/// how many schools are bound to this exact version now (EDP-26).
/// </summary>
public record CountryPackDto(string Code, string Name, int Version, bool IsActive, int BoundSchools);
