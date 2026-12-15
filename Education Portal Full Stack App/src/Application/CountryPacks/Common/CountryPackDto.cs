using EducationPortal.Domain.Entities;

namespace EducationPortal.Application.CountryPacks.Common;

/// <summary>A country pack as the master portal lists it: its code, name, version and whether it can be bound to a school.</summary>
public record CountryPackDto(string Code, string Name, int Version, bool IsActive)
{
    public static CountryPackDto From(CountryPack pack) => new(pack.Code, pack.Name, pack.Version, pack.IsActive);
}
