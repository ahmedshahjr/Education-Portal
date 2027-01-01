using EducationPortal.Application.Common.Interfaces;

namespace EducationPortal.Application.Households.Common;

/// <summary>
/// Finds the households a student could join because a sibling of the same school already has one with the same guardian
/// phone (EDP-31). Phones are compared by <see cref="GuardianPhoneKeys"/>, so <c>0300 1234567</c> matches <c>+92 300 1234567</c>
/// in a school in Pakistan. The caller decides what to do: the auto-link links only a single match, and the admission form
/// does the same when it is saved. Several matches never link anything (no silent merge).
/// </summary>
public sealed class SiblingHouseholdFinder
{
    /// <summary>The reason written with an automatic link. Staff can change it by placing the student by hand.</summary>
    public const string AutoLinkReason = "Same guardian phone as a sibling in this household";

    private readonly IApplicationDbContext _context;
    private readonly GuardianPhoneKeys _phoneKeys;

    public SiblingHouseholdFinder(IApplicationDbContext context, GuardianPhoneKeys phoneKeys)
    {
        _context = context;
        _phoneKeys = phoneKeys;
    }

    /// <summary>The distinct households of this school whose students share the guardian phone. The student itself is left out.</summary>
    public async Task<IReadOnlyList<int>> MatchingHouseholdIdsAsync(string guardianPhone, int? excludeProfileId, CancellationToken cancellationToken)
    {
        var keyOf = await _phoneKeys.ForCurrentSchoolAsync(cancellationToken);
        var key = keyOf(guardianPhone);
        var siblings = await _context.StudentProfiles
            .Where(s => s.HouseholdId != null && (excludeProfileId == null || s.Id != excludeProfileId))
            .Select(s => new { s.HouseholdId, s.GuardianPhone })
            .ToListAsync(cancellationToken);

        return siblings
            .Where(s => keyOf(s.GuardianPhone) == key)
            .Select(s => s.HouseholdId!.Value)
            .Distinct()
            .ToList();
    }
}
