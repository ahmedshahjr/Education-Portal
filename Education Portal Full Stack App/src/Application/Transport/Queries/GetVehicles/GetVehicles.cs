using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Queries.GetVehicles;

/// <summary>Lists the vehicles of the school's campuses, or of one campus, by plate. Needs the Transport module and the View right.</summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.View)]
public record GetVehiclesQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this campus's vehicles, or every campus when left out.</summary>
    public Guid? CampusId { get; init; }
}

public class GetVehiclesQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public GetVehiclesQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _time = time;
    }

    public async Task<IReadOnlyList<VehicleDto>> Handle(GetVehiclesQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await CalendarRules.ResolveOptionalCampusAsync(_context, schoolId, request.CampusId, cancellationToken);
        if (campusId is { } campusIdToCheck)
        {
            await _campusAccess.EnsureCampusAsync(campusIdToCheck, ModuleCode.Transport, AccessRight.View, cancellationToken);
        }

        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Transport, AccessRight.View, cancellationToken);

        var vehicles = await _context.Vehicles
            .AsNoTracking()
            .Where(v => v.SchoolId == schoolId && (campusId == null || v.CampusId == campusId))
            .Where(v => allowed == null || allowed.Contains(v.CampusId))
            .Join(_context.Campuses, v => v.CampusId, k => k.Id, (v, k) => new { Vehicle = v, CampusPublicId = k.PublicId })
            .OrderBy(x => x.Vehicle.PlateNumber)
            .ToListAsync(cancellationToken);

        var staffIds = vehicles
            .SelectMany(x => new[] { x.Vehicle.DriverUserDetailsId, x.Vehicle.ConductorUserDetailsId })
            .OfType<int>()
            .Distinct()
            .ToList();
        var clearances = await _context.StaffClearances
            .AsNoTracking()
            .Where(c => c.SchoolId == schoolId && staffIds.Contains(c.UserDetailsId) && c.Status == ClearanceStatus.Verified && c.ExpiryDate != null)
            .Select(c => new { c.UserDetailsId, c.Type, Expiry = c.ExpiryDate!.Value })
            .ToListAsync(cancellationToken);

        // The open seats of every route that runs each vehicle, the same count the seat cap uses.
        var vehicleIds = vehicles.Select(x => x.Vehicle.Id).ToList();
        var seatsTaken = await (
            from a in _context.StudentTransportAllocations.AsNoTracking()
            join r in _context.TransportRoutes.AsNoTracking() on a.RouteId equals r.Id
            where a.SchoolId == schoolId && a.EndedOn == null && r.VehicleId != null && vehicleIds.Contains(r.VehicleId.Value)
            group a by r.VehicleId!.Value into g
            select new { VehicleId = g.Key, Taken = g.Count() })
            .ToDictionaryAsync(x => x.VehicleId, x => x.Taken, cancellationToken);

        var crew = await _context.UserDetails
            .AsNoTracking()
            .Where(u => u.SchoolId == schoolId && staffIds.Contains(u.Id))
            .Select(u => new { u.Id, u.PublicId, Name = u.FirstName + " " + u.LastName })
            .ToDictionaryAsync(u => u.Id, cancellationToken);
        var routeNames = (await _context.TransportRoutes
                .AsNoTracking()
                .Where(r => r.SchoolId == schoolId && r.VehicleId != null && vehicleIds.Contains(r.VehicleId.Value))
                .OrderBy(r => r.Name)
                .Select(r => new { VehicleId = r.VehicleId!.Value, r.Name })
                .ToListAsync(cancellationToken))
            .GroupBy(r => r.VehicleId)
            .ToDictionary(g => g.Key, g => string.Join(", ", g.Select(r => r.Name)));

        var today = DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
        return vehicles
            .Select(x => new
            {
                x.Vehicle,
                x.CampusPublicId,
                Driver = x.Vehicle.DriverUserDetailsId is { } driverId ? crew.GetValueOrDefault(driverId) : null,
                Conductor = x.Vehicle.ConductorUserDetailsId is { } conductorId ? crew.GetValueOrDefault(conductorId) : null,
            })
            .Select(x => new VehicleDto(
                x.Vehicle.PublicId,
                x.CampusPublicId,
                x.Vehicle.PlateNumber,
                x.Vehicle.SeatCapacity,
                x.Vehicle.FitnessExpiry,
                x.Vehicle.InsuranceExpiry,
                DriverComplianceRules.Evaluate(
                    x.Vehicle.DriverUserDetailsId is not null,
                    clearances.Where(c => c.UserDetailsId == x.Vehicle.DriverUserDetailsId).Select(c => (c.Type, c.Expiry)),
                    today),
                DriverComplianceRules.Evaluate(
                    x.Vehicle.ConductorUserDetailsId is not null,
                    clearances.Where(c => c.UserDetailsId == x.Vehicle.ConductorUserDetailsId).Select(c => (c.Type, c.Expiry)),
                    today),
                seatsTaken.GetValueOrDefault(x.Vehicle.Id),
                x.Driver?.PublicId,
                x.Driver?.Name,
                x.Conductor?.PublicId,
                x.Conductor?.Name,
                routeNames.GetValueOrDefault(x.Vehicle.Id)))
            .ToList();
    }
}
