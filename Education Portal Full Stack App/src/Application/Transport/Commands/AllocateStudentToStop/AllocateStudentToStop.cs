using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Commands.AllocateStudentToStop;

/// <summary>
/// Gives a student a seat on a route, at one of its stops. The route needs a vehicle, the student must be on the campus, the student
/// holds no other open seat, and the route must have a free seat. Needs the Transport module and the Create right.
/// </summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.Create)]
public record AllocateStudentToStopCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid RouteId { get; init; }

    public Guid StopId { get; init; }

    /// <summary>The student's person id, as the student directory returns it.</summary>
    public Guid StudentId { get; init; }
}

public class AllocateStudentToStopCommandValidator : AbstractValidator<AllocateStudentToStopCommand>
{
    public AllocateStudentToStopCommandValidator()
    {
        RuleFor(a => a.RouteId).NotEmpty();
        RuleFor(a => a.StopId).NotEmpty();
        RuleFor(a => a.StudentId).NotEmpty();
    }
}

public class AllocateStudentToStopCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public AllocateStudentToStopCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider time)
    {
        _time = time;
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(AllocateStudentToStopCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var route = await _context.TransportRoutes.FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RouteId, cancellationToken);
        Guard.Against.NotFound(request.RouteId, route);
        await _campusAccess.EnsureCampusAsync(route.CampusId, ModuleCode.Transport, AccessRight.Create, cancellationToken);

        if (route.VehicleId is not { } vehicleId)
        {
            throw TransportRules.Invalid("RouteId", ValidationMessages.TransportRouteHasNoVehicle);
        }

        var vehicle = await _context.Vehicles.FirstAsync(v => v.Id == vehicleId, cancellationToken);

        // Dispatch is refused while the vehicle's driver is not cleared (EDP-71 driver gate, re-checked here).
        if (vehicle.DriverUserDetailsId is { } driverId)
        {
            await StaffClearanceRules.EnsureClearedAsync(_context, _time, driverId, ClearanceType.DrivingLicence, cancellationToken);
            await StaffClearanceRules.EnsureClearedAsync(_context, _time, driverId, ClearanceType.PoliceClearance, cancellationToken);
        }

        var stop = await _context.RouteStops.FirstOrDefaultAsync(s => s.SchoolId == schoolId && s.RouteId == route.Id && s.PublicId == request.StopId, cancellationToken);
        Guard.Against.NotFound(request.StopId, stop);

        var student = await _context.StudentProfiles.FirstOrDefaultAsync(s => s.SchoolId == schoolId && s.UserDetails.PublicId == request.StudentId, cancellationToken);
        Guard.Against.NotFound(request.StudentId, student);
        if (!await _context.UserCampuses.AnyAsync(uc => uc.UserDetailsId == student.UserDetailsId && uc.CampusId == route.CampusId, cancellationToken))
        {
            throw TransportRules.Invalid("StudentId", ValidationMessages.TransportStudentNotOnCampus);
        }

        if (await _context.StudentTransportAllocations.AnyAsync(a => a.SchoolId == schoolId && a.StudentUserDetailsId == student.UserDetailsId && a.EndedOn == null, cancellationToken))
        {
            throw TransportRules.Invalid("StudentId", ValidationMessages.TransportStudentAlreadyAllocated);
        }

        // The seat cap is checked against the open allocations of the route in this save.
        var seatsTaken = await _context.StudentTransportAllocations.CountAsync(a => a.RouteId == route.Id && a.EndedOn == null, cancellationToken);
        if (seatsTaken >= vehicle.SeatCapacity)
        {
            throw TransportRules.Invalid("RouteId", ValidationMessages.TransportNoSeatsLeft);
        }

        var allocation = StudentTransportAllocation.Create(schoolId, route.CampusId, student.UserDetailsId, route.Id, stop.Id, DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime));
        _context.StudentTransportAllocations.Add(allocation);
        await _context.SaveChangesAsync(cancellationToken);

        return allocation.PublicId;
    }
}
