using EducationPortal.Application.Common.Interfaces;

namespace EducationPortal.Application.Households.Common;

/// <summary>
/// Finds the households a student could join because a sibling of the same school already has one with the same guardian
/// phone, in any format (EDP-31). The caller decides what to do: the auto-link links only a single match, and the admission
/// form does the same when it is saved.
/// </summary>
public sealed class SiblingHouseholdFinder
{
    /// <summary>The reason written with an automatic link. Staff can change it by placing the student by hand.</summary>
    public const string AutoLinkReason = "Same guardian phone as a sibling in this household";

    private readonly IApplicationDbContext _context;

    public SiblingHouseholdFinder(IApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>The distinct households of this school whose students share the guardian phone. The student itself is left out.</summary>
    public async Task<IReadOnlyList<int>> MatchingHouseholdIdsAsync(string guardianPhone, int? excludeProfileId, CancellationToken cancellationToken)
    {
        var phone = NormalizePhone(guardianPhone);
        var siblings = await _context.StudentProfiles
            .Where(s => s.HouseholdId != null && (excludeProfileId == null || s.Id != excludeProfileId))
            .Select(s => new { s.HouseholdId, s.GuardianPhone })
            .ToListAsync(cancellationToken);

        return siblings
            .Where(s => NormalizePhone(s.GuardianPhone) == phone)
            .Select(s => s.HouseholdId!.Value)
            .Distinct()
            .ToList();
    }

    /// <summary>Keeps the digits and a leading plus, so "+1 555-555-0100" and "+15555550100" compare equal.</summary>
    private static string NormalizePhone(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        return phone.TrimStart().StartsWith('+') ? "+" + digits : digits;
    }
}
