using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Transport.Queries.GetTransportAllocations;

/// <summary>
/// Lists the student seats of the school's campuses, or of one campus, with optional route, vehicle and state filters (EDP-71). Needs the
/// Transport module and the View right; a user only sees the campuses they hold the right on.
/// </summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.View)]
public record GetTransportAllocationsQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this campus's seats, or every campus when left out.</summary>
    public Guid? CampusId { get; init; }

    /// <summary>Only the seats on this route, when given.</summary>
    public Guid? RouteId { get; init; }

    /// <summary>Only the seats on the route that is put on this vehicle, when given.</summary>
    public Guid? VehicleId { get; init; }

    /// <summary>All seats, the open ones or the ended ones.</summary>
    public AllocationState State { get; init; } = AllocationState.All;
}

public class GetTransportAllocationsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetTransportAllocationsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<TransportAllocationDto>> Handle(GetTransportAllocationsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await CalendarRules.ResolveOptionalCampusAsync(_context, schoolId, request.CampusId, cancellationToken);
        if (campusId is { } campusIdToCheck)
        {
            await _campusAccess.EnsureCampusAsync(campusIdToCheck, ModuleCode.Transport, AccessRight.View, cancellationToken);
        }

        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Transport, AccessRight.View, cancellationToken);

        var routes = await _context.TransportRoutes
            .AsNoTracking()
            .Where(r => r.SchoolId == schoolId && (campusId == null || r.CampusId == campusId))
            .Where(r => allowed == null || allowed.Contains(r.CampusId))
            .ToListAsync(cancellationToken);
        var vehicleIds = routes.Where(r => r.VehicleId != null).Select(r => r.VehicleId!.Value).Distinct().ToList();
        var vehicles = await _context.Vehicles
            .AsNoTracking()
            .Where(v => v.SchoolId == schoolId && vehicleIds.Contains(v.Id))
            .ToDictionaryAsync(v => v.Id, v => v.PublicId, cancellationToken);

        var routeIds = routes
            .Where(r => request.RouteId is not { } route || r.PublicId == route)
            .Where(r => request.VehicleId is not { } vehicle || (r.VehicleId != null && vehicles.TryGetValue(r.VehicleId.Value, out var vehiclePublicId) && vehiclePublicId == vehicle))
            .Select(r => r.Id)
            .ToList();

        var seats = await _context.StudentTransportAllocations
            .AsNoTracking()
            .Where(a => a.SchoolId == schoolId && routeIds.Contains(a.RouteId))
            .Where(a => request.State == AllocationState.All
                || (request.State == AllocationState.Active && a.EndedOn == null)
                || (request.State == AllocationState.Ended && a.EndedOn != null))
            .ToListAsync(cancellationToken);

        var routeById = routes.ToDictionary(r => r.Id);
        var studentIds = seats.Select(a => a.StudentUserDetailsId).Distinct().ToList();
        var stopIds = seats.Select(a => a.RouteStopId).Distinct().ToList();
        var students = await _context.UserDetails
            .AsNoTracking()
            .Where(u => u.SchoolId == schoolId && studentIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => (u.PublicId, Name: u.FirstName + " " + u.LastName), cancellationToken);
        var stops = await _context.RouteStops
            .AsNoTracking()
            .Where(s => s.SchoolId == schoolId && stopIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => (s.PublicId, s.Name, s.MonthlyFee), cancellationToken);

        var currency = await SchoolCurrency.FindAsync(_context, schoolId, cancellationToken);
        var classes = await TransportStudentClasses.LoadAsync(_context, schoolId, studentIds, cancellationToken);

        return seats
            .Where(a => allowed == null || allowed.Contains(a.CampusId))
            .OrderBy(a => routeById[a.RouteId].Name)
            .ThenBy(a => students[a.StudentUserDetailsId].Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(a => new TransportAllocationDto(
                a.PublicId,
                students[a.StudentUserDetailsId].PublicId,
                students[a.StudentUserDetailsId].Name,
                routeById[a.RouteId].PublicId,
                routeById[a.RouteId].Name,
                routeById[a.RouteId].VehicleId is { } vid ? vehicles[vid] : null,
                stops[a.RouteStopId].PublicId,
                stops[a.RouteStopId].Name,
                stops[a.RouteStopId].MonthlyFee,
                a.StartedOn,
                a.EndedOn,
                a.EndedOn == null,
                currency.CurrencyCode,
                currency.CurrencyDecimals,
                classes.GetValueOrDefault((a.StudentUserDetailsId, a.CampusId))?.Level,
                classes.GetValueOrDefault((a.StudentUserDetailsId, a.CampusId))?.SectionName))
            .ToList();
    }
}
