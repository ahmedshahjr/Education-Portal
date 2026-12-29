using EducationPortal.Application.Campuses.Common;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Overview.Common;

/// <summary>Which campuses the signed-in user may count one module's records in, for the school dashboard charts.</summary>
public class OverviewCampusScope
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ICampusAccess _campusAccess;
    private readonly IModuleAccess _moduleAccess;

    public OverviewCampusScope(
        IApplicationDbContext context,
        ICurrentTenant tenant,
        ICampusAccess campusAccess,
        IModuleAccess moduleAccess)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _moduleAccess = moduleAccess;
    }

    /// <summary>
    /// The internal id of the campus the request names, or null for every campus. Another school's campus is not found (404)
    /// and a campus the user may not view in the Campus module is refused (403).
    /// </summary>
    public async Task<int?> ResolveFilterAsync(Guid? campusId, CancellationToken cancellationToken)
    {
        if (campusId is not { } publicId)
        {
            return null;
        }

        var id = await _context.Campuses.ResolveIdAsync(publicId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(id, ModuleCode.Campus, AccessRight.View, cancellationToken);
        return id;
    }

    /// <summary>
    /// The campuses (of the school, narrowed to <paramref name="campusId"/>) where the module is on and the user has its View
    /// right. Empty when there are none, so the caller shows nothing rather than a zero.
    /// </summary>
    public async Task<IReadOnlyList<int>> ViewableAsync(ModuleCode module, int? campusId, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(module, AccessRight.View, cancellationToken);
        var campuses = await _context.Campuses
            .AsNoTracking()
            .Where(c => campusId == null || c.Id == campusId)
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        var viewable = new List<int>();
        foreach (var id in campuses.Where(id => allowed is null || allowed.Contains(id)))
        {
            if (await _moduleAccess.HasModuleAsync(_tenant.SchoolId, module, id, cancellationToken))
            {
                viewable.Add(id);
            }
        }

        return viewable;
    }
}
