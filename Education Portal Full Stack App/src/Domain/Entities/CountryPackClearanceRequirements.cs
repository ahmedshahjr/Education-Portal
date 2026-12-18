using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// The clearances a country pack requires before its staff can take a gated duty (EDP-53). The lists are empty for every pack:
/// the product owner has not yet supplied the legal list per country, and the repository holds no source for it, so none is
/// invented here (decision 2026-12-18). A pack without an entry requires nothing. Fill an entry only from the product owner's
/// list, and add a test that proves it.
/// </summary>
public static class CountryPackClearanceRequirements
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<ClearanceType>> Required =
        new Dictionary<string, IReadOnlyList<ClearanceType>>(StringComparer.Ordinal);

    /// <summary>The clearance types a pack requires. Empty when the pack has no entry.</summary>
    public static IReadOnlyList<ClearanceType> For(string packCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packCode);
        return Required.TryGetValue(packCode.Trim().ToUpperInvariant(), out var types) ? types : [];
    }
}
