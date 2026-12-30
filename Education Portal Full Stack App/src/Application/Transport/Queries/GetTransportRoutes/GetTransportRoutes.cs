using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Queries.GetTransportRoutes;

/// <summary>Lists the routes of the school's campuses, or of one campus, by name. Needs the Transport module and the View right.</summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.View)]
public record GetTransportRoutesQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this campus's routes, or every campus when left out.</summary>
    public Guid? CampusId { get; init; }
}

public class GetTransportRoutesQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetTransportRoutesQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<TransportRouteDto>> Handle(GetTransportRoutesQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await CalendarRules.ResolveOptionalCampusAsync(_context, schoolId, request.CampusId, cancellationToken);
        if (campusId is { } campusIdToCheck)
        {
            await _campusAccess.EnsureCampusAsync(campusIdToCheck, ModuleCode.Transport, AccessRight.View, cancellationToken);
        }

        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Transport, AccessRight.View, cancellationToken);

        return await _context.TransportRoutes
            .AsNoTracking()
            .Where(r => r.SchoolId == schoolId && (campusId == null || r.CampusId == campusId))
            .Where(r => allowed == null || allowed.Contains(r.CampusId))
            .Join(_context.Campuses, r => r.CampusId, k => k.Id, (r, k) => new { Route = r, CampusPublicId = k.PublicId })
            .OrderBy(x => x.Route.Name)
            .Select(x => new TransportRouteDto(x.Route.PublicId, x.CampusPublicId, x.Route.Name, _context.RouteStops.Count(s => s.RouteId == x.Route.Id), x.Route.PendingSince != null))
            .ToListAsync(cancellationToken);
    }
}
