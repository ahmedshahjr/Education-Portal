using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Queries.GetTransportRouteDetail;

/// <summary>Reads one route with its stops in pickup order. Needs the Transport module and the View right on the route's campus.</summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.View)]
public record GetTransportRouteDetailQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The route's public id.</summary>
    public Guid RouteId { get; init; }
}

public class GetTransportRouteDetailQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;

    public GetTransportRouteDetailQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IUser user)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _user = user;
    }

    public async Task<TransportRouteDetailDto> Handle(GetTransportRouteDetailQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var route = await _context.TransportRoutes
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RouteId, cancellationToken);
        Guard.Against.NotFound(request.RouteId, route);
        await _campusAccess.EnsureCampusAsync(route.CampusId, ModuleCode.Transport, AccessRight.View, cancellationToken);

        var campusPublicId = await _context.Campuses
            .Where(k => k.Id == route.CampusId)
            .Select(k => k.PublicId)
            .SingleAsync(cancellationToken);

        var stops = await _context.RouteStops
            .AsNoTracking()
            .Where(s => s.SchoolId == schoolId && s.RouteId == route.Id)
            .OrderBy(s => s.Sequence)
            .Select(s => new RouteStopDto(s.PublicId, s.Name, s.PickupTime, s.Sequence, s.MonthlyFee, s.DropOffTime))
            .ToListAsync(cancellationToken);

        var vehiclePublicId = await _context.Vehicles
            .Where(v => v.Id == route.VehicleId)
            .Select(v => (Guid?)v.PublicId)
            .SingleOrDefaultAsync(cancellationToken);

        var approval = new RouteApprovalDto(
            route.PendingSince,
            route.ApprovedAt,
            route.ChangeNumber,
            _user.Id is { } userId && route.PendingChangedBy.Contains(userId));

        return new TransportRouteDetailDto(route.PublicId, campusPublicId, route.Name, stops, vehiclePublicId, approval);
    }
}
