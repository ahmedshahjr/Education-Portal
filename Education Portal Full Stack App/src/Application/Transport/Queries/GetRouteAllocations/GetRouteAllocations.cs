using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Queries.GetRouteAllocations;

/// <summary>
/// Lists the students with an open seat on a route, in stop order (the route's passenger roster, EDP-71). Ended seats are not listed.
/// Needs the Transport module and the View right on the route's campus.
/// </summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.View)]
public record GetRouteAllocationsQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The route's public id.</summary>
    public Guid RouteId { get; init; }
}

public class GetRouteAllocationsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetRouteAllocationsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<RouteAllocationDto>> Handle(GetRouteAllocationsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var route = await _context.TransportRoutes
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RouteId, cancellationToken);
        Guard.Against.NotFound(request.RouteId, route);
        await _campusAccess.EnsureCampusAsync(route.CampusId, ModuleCode.Transport, AccessRight.View, cancellationToken);

        var seats = await _context.StudentTransportAllocations
            .AsNoTracking()
            .Where(a => a.SchoolId == schoolId && a.RouteId == route.Id && a.EndedOn == null)
            .ToListAsync(cancellationToken);

        var studentIds = seats.Select(a => a.StudentUserDetailsId).Distinct().ToList();
        var stopIds = seats.Select(a => a.RouteStopId).Distinct().ToList();

        var students = await _context.UserDetails
            .AsNoTracking()
            .Where(u => u.SchoolId == schoolId && studentIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => (u.PublicId, Name: u.FirstName + " " + u.LastName), cancellationToken);
        var stops = await _context.RouteStops
            .AsNoTracking()
            .Where(s => s.SchoolId == schoolId && stopIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => (s.PublicId, s.Name, s.Sequence), cancellationToken);

        return seats
            .OrderBy(a => stops[a.RouteStopId].Sequence)
            .ThenBy(a => students[a.StudentUserDetailsId].Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(a => new RouteAllocationDto(
                a.PublicId,
                students[a.StudentUserDetailsId].PublicId,
                students[a.StudentUserDetailsId].Name,
                stops[a.RouteStopId].PublicId,
                stops[a.RouteStopId].Name,
                a.StartedOn))
            .ToList();
    }
}
