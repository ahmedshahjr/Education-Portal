using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.SchoolPublicPage.Common;

/// <summary>
/// The public page speaks for the whole school, so changing it needs the right on every campus of the school, the same
/// rule as a whole-school holiday (ADR-027). A role limited to some campuses can read the page but not change it.
/// </summary>
public static class SchoolWideAccess
{
    public static async Task EnsureAsync(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        int schoolId,
        AccessRight right,
        CancellationToken cancellationToken)
    {
        var campusIds = await context.Campuses.Where(c => c.SchoolId == schoolId).Select(c => c.Id).ToListAsync(cancellationToken);
        foreach (var campusId in campusIds)
        {
            await campusAccess.EnsureCampusAsync(campusId, ModuleCode.School, right, cancellationToken);
        }
    }
}
