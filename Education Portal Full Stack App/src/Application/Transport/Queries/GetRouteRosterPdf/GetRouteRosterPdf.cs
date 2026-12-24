using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Transport.Queries.GetRouteRosterPdf;

/// <summary>What the roster PDF shows: the school, the route, its vehicle and one row per open seat in stop order.</summary>
public sealed record RouteRosterPdfModel(string SchoolName, string RouteName, string? PlateNumber, IReadOnlyList<RouteRosterPdfRow> Rows);

/// <summary>One passenger: the stop and pickup time, the student's name and the day the seat started.</summary>
public sealed record RouteRosterPdfRow(string StopName, TimeOnly PickupTime, string StudentName, DateOnly StartedOn);

/// <summary>
/// The passenger roster of a route as a PDF (EDP-71). Only open seats are listed. Needs the Transport module and the View right on the
/// route's campus. The PDF holds student names, so it is not logged.
/// </summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.View)]
public record GetRouteRosterPdfQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid RouteId { get; init; }
}

public class GetRouteRosterPdfQueryValidator : AbstractValidator<GetRouteRosterPdfQuery>
{
    public GetRouteRosterPdfQueryValidator()
    {
        RuleFor(q => q.RouteId).NotEmpty();
    }
}

public class GetRouteRosterPdfQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IRouteRosterPdfRenderer _renderer;

    public GetRouteRosterPdfQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IRouteRosterPdfRenderer renderer)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _renderer = renderer;
    }

    /// <summary>Returns the roster PDF and its file name.</summary>
    public async Task<(byte[] Content, string FileName)> Handle(GetRouteRosterPdfQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var route = await _context.TransportRoutes.AsNoTracking()
            .FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RouteId, cancellationToken);
        Guard.Against.NotFound(request.RouteId, route);
        await _campusAccess.EnsureCampusAsync(route.CampusId, ModuleCode.Transport, AccessRight.View, cancellationToken);

        var schoolName = await _context.Schools.AsNoTracking().Where(s => s.Id == schoolId).Select(s => s.Name).FirstAsync(cancellationToken);
        var plate = route.VehicleId is { } vehicleId
            ? await _context.Vehicles.AsNoTracking().Where(v => v.Id == vehicleId).Select(v => v.PlateNumber).FirstOrDefaultAsync(cancellationToken)
            : null;

        var rows = await (
            from a in _context.StudentTransportAllocations.AsNoTracking()
            join s in _context.RouteStops.AsNoTracking() on a.RouteStopId equals s.Id
            join u in _context.UserDetails.AsNoTracking() on a.StudentUserDetailsId equals u.Id
            where a.RouteId == route.Id && a.EndedOn == null
            orderby s.Sequence, s.Name, u.LastName, u.FirstName
            select new RouteRosterPdfRow(s.Name, s.PickupTime, u.FirstName + " " + u.LastName, a.StartedOn))
            .ToListAsync(cancellationToken);

        var model = new RouteRosterPdfModel(schoolName, route.Name, plate, rows);
        return (_renderer.Render(model), $"route-roster-{route.PublicId:N}.pdf");
    }
}
