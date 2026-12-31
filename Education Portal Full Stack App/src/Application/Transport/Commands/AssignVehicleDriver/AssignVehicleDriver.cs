using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Commands.AssignVehicleDriver;

/// <summary>
/// Sets the driver of a vehicle. The driver needs a verified, unexpired driving licence and police clearance from HR (EDP-71, driver gate),
/// otherwise the request is refused with <c>CLEARANCE_REQUIRED</c>. Needs the Transport module and the Edit right.
/// </summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.Edit)]
public record AssignVehicleDriverCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid VehicleId { get; init; }

    /// <summary>The driver's person id, as the staff directory returns it.</summary>
    public Guid DriverId { get; init; }
}

public class AssignVehicleDriverCommandValidator : AbstractValidator<AssignVehicleDriverCommand>
{
    public AssignVehicleDriverCommandValidator()
    {
        RuleFor(a => a.VehicleId).NotEmpty();
        RuleFor(a => a.DriverId).NotEmpty();
    }
}

public class AssignVehicleDriverCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public AssignVehicleDriverCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _time = time;
    }

    public async Task Handle(AssignVehicleDriverCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.SchoolId == schoolId && v.PublicId == request.VehicleId, cancellationToken);
        Guard.Against.NotFound(request.VehicleId, vehicle);
        await _campusAccess.EnsureCampusAsync(vehicle.CampusId, ModuleCode.Transport, AccessRight.Edit, cancellationToken);

        var driverId = await VehicleCrewRules.ResolveClearedAsync(_context, _time, schoolId, request.DriverId, nameof(request.DriverId), cancellationToken);

        vehicle.AssignDriver(driverId);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
