using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Households.Common;

/// <summary>
/// Puts a newly admitted child into a household (EDP-29, EDP-31). A single household of a sibling with the same guardian phone
/// takes the child; with none, a new household is created; with several, staff choose by hand. Call it inside the admission's
/// transaction.
/// </summary>
public sealed class AdmissionHouseholdPlacer
{
    /// <summary>The reason written when the admission starts a household of its own.</summary>
    public const string NewHouseholdReason = "New household created at admission";

    private const string CodePrefix = "ADM";

    private readonly IApplicationDbContext _context;
    private readonly SiblingHouseholdFinder _siblings;

    public AdmissionHouseholdPlacer(IApplicationDbContext context, SiblingHouseholdFinder siblings)
    {
        _context = context;
        _siblings = siblings;
    }

    public async Task PlaceAsync(StudentProfile profile, string guardianPhone, CancellationToken cancellationToken)
    {
        var matches = await _siblings.MatchingHouseholdIdsAsync(guardianPhone, excludeProfileId: null, cancellationToken);
        if (matches.Count > 1)
        {
            return;
        }

        if (matches is [var householdId])
        {
            var sibling = await _context.Households.FirstAsync(h => h.Id == householdId, cancellationToken);
            profile.AssignToHousehold(sibling, SiblingHouseholdFinder.AutoLinkReason);
            return;
        }

        var household = Household.Create(profile.SchoolId, HouseholdCodes.New(CodePrefix));
        _context.Households.Add(household);
        await _context.SaveChangesAsync(cancellationToken);
        profile.AssignToHousehold(household, NewHouseholdReason);
    }
}
