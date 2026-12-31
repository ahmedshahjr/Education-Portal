using EducationPortal.Application.Common.Models;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Commands.CreateVehicle;

/// <summary>
/// Adds a vehicle to a campus of the school, with its driver and conductor when they are known. Plates are unique per campus. The driver and
/// the conductor need their HR clearances, otherwise the request is refused with <c>CLEARANCE_REQUIRED</c> and nothing is saved. Needs the Transport module and the Create right.
/// </summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.Create)]
public record CreateVehicleCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid CampusId { get; init; }

    public string PlateNumber { get; init; } = string.Empty;

    public int SeatCapacity { get; init; }

    public DateOnly FitnessExpiry { get; init; }

    public DateOnly InsuranceExpiry { get; init; }

    /// <summary>The driver's person id, as the staff directory returns it, or nothing for no driver yet.</summary>
    public Guid? DriverId { get; init; }

    /// <summary>The conductor's person id, as the staff directory returns it, or nothing for no conductor yet.</summary>
    public Guid? ConductorId { get; init; }
}

public class CreateVehicleCommandValidator : AbstractValidator<CreateVehicleCommand>
{
    public CreateVehicleCommandValidator()
    {
        RuleFor(v => v.CampusId).NotEmpty();
        TransportRules.VehicleFields(this, v => v.PlateNumber, v => v.SeatCapacity);
    }
}

public class CreateVehicleCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public CreateVehicleCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _time = time;
    }

    public async Task<Guid> Handle(CreateVehicleCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Transport, AccessRight.Create, cancellationToken);

        await TransportRules.EnsurePlateFreeAsync(_context, campusId, request.PlateNumber, cancellationToken);

        var vehicle = Vehicle.Create(schoolId, campusId, request.PlateNumber, request.SeatCapacity, request.FitnessExpiry, request.InsuranceExpiry);
        if (request.DriverId is { } driver)
        {
            vehicle.AssignDriver(await VehicleCrewRules.ResolveClearedAsync(_context, _time, schoolId, driver, nameof(request.DriverId), cancellationToken));
        }

        if (request.ConductorId is { } conductor)
        {
            vehicle.AssignConductor(await VehicleCrewRules.ResolveClearedAsync(_context, _time, schoolId, conductor, nameof(request.ConductorId), cancellationToken));
        }

        _context.Vehicles.Add(vehicle);
        await _context.SaveChangesAsync(cancellationToken);

        return vehicle.PublicId;
    }
}
