namespace EducationPortal.Application.CountryPacks.Common;

/// <summary>The country pack a school is bound to: its code, name and version (EDP-27).</summary>
public record SchoolCountryPackDto(string Code, string Name, int Version);
