using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Common;

/// <summary>
/// The sibling rank of every active student in the given households (EDP-40 rule): ordered by admission date, then the internal
/// id, so billing and the rank query agree. Keyed by the student's person id (<c>UserDetails.Id</c>).
/// </summary>
public static class SiblingRanks
{
    public static async Task<Dictionary<int, (int Rank, int Size)>> ForHouseholdsAsync(
        IApplicationDbContext context,
        IEnumerable<int> householdIds,
        CancellationToken cancellationToken)
    {
        var ids = householdIds.Distinct().ToList();
        var result = new Dictionary<int, (int Rank, int Size)>();
        if (ids.Count == 0)
        {
            return result;
        }

        var members = await context.StudentProfiles.AsNoTracking()
            .Where(s => s.HouseholdId != null && ids.Contains(s.HouseholdId.Value) && s.Status == StudentStatus.Active)
            .OrderBy(s => s.AdmissionDate).ThenBy(s => s.Id)
            .Select(s => new { s.HouseholdId, s.UserDetailsId })
            .ToListAsync(cancellationToken);

        foreach (var group in members.GroupBy(m => m.HouseholdId))
        {
            var size = group.Count();
            var rank = 0;
            foreach (var member in group)
            {
                rank++;
                result[member.UserDetailsId] = (rank, size);
            }
        }

        return result;
    }
}
