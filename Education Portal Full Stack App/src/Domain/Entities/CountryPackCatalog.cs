namespace EducationPortal.Domain.Entities;

/// <summary>
/// The Phase 1 country packs (EDP-26): AE, SA, PK and GLOBAL_DEFAULT, version 1. Only the identity is seeded. The regional
/// field schemas, terminology, tax and gateway settings are TODO until the product specification is in the repository.
/// </summary>
public static class CountryPackCatalog
{
    public static IReadOnlyList<CountryPack> CreatePacks() =>
    [
        CountryPack.Create("AE", "United Arab Emirates", version: 1),
        CountryPack.Create("SA", "Saudi Arabia", version: 1),
        CountryPack.Create("PK", "Pakistan", version: 1),
        CountryPack.Create(CountryPack.GlobalDefaultCode, "Global default", version: 1),
    ];
}
