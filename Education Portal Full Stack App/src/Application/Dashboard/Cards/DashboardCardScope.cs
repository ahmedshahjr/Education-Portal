using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Dashboard.Cards;

/// <summary>The campuses a card may read: <paramref name="AllowedCampusIds"/> is null for every campus of the school.</summary>
public sealed record CardCampuses(IReadOnlyCollection<int>? AllowedCampusIds);

/// <summary>
/// The one check every dashboard card makes: its module is on for the school (or the filtered campus) and the user has its View
/// right somewhere. Null means the card is left out.
/// </summary>
public class DashboardCardScope
{
    private readonly IModuleAccess _moduleAccess;
    private readonly ICampusAccess _campusAccess;

    public DashboardCardScope(IModuleAccess moduleAccess, ICampusAccess campusAccess)
    {
        _moduleAccess = moduleAccess;
        _campusAccess = campusAccess;
    }

    public async Task<CardCampuses?> ForAsync(ModuleCode module, int schoolId, int? campusId, CancellationToken cancellationToken)
    {
        if (!await _moduleAccess.HasModuleAsync(schoolId, module, campusId, cancellationToken))
        {
            return null;
        }

        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(module, AccessRight.View, cancellationToken))?.ToList();
        return allowed is { Count: 0 } ? null : new CardCampuses(allowed);
    }
}
