using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Commands.UpdateVehicle;

/// <summary>
/// Changes a vehicle, its driver and its conductor in one save. A new driver or conductor needs the HR clearances, otherwise the request is
/// refused with <c>CLEARANCE_REQUIRED</c> and nothing is saved. The vehicle keeps its campus, and its seats cannot drop below the ones
/// students hold. Needs the Transport module and the Edit right.
/// </summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.Edit)]
public record UpdateVehicleCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid VehicleId { get; init; }

    public string PlateNumber { get; init; } = string.Empty;

    public int SeatCapacity { get; init; }

    public DateOnly FitnessExpiry { get; init; }

    public DateOnly InsuranceExpiry { get; init; }

    /// <summary>The driver's person id, as the staff directory returns it, or nothing for no driver; leaving it out removes the current one.</summary>
    public Guid? DriverId { get; init; }

    /// <summary>The conductor's person id, as the staff directory returns it, or nothing for no conductor; leaving it out removes the current one.</summary>
    public Guid? ConductorId { get; init; }
}

public class UpdateVehicleCommandValidator : AbstractValidator<UpdateVehicleCommand>
{
    public UpdateVehicleCommandValidator()
    {
        RuleFor(v => v.VehicleId).NotEmpty();
        TransportRules.VehicleFields(this, v => v.PlateNumber, v => v.SeatCapacity);
        RuleFor(v => v.FitnessExpiry).NotEmpty();
        RuleFor(v => v.InsuranceExpiry).NotEmpty();
    }
}

public class UpdateVehicleCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public UpdateVehicleCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _time = time;
    }

    public async Task Handle(UpdateVehicleCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.SchoolId == schoolId && v.PublicId == request.VehicleId, cancellationToken);
        Guard.Against.NotFound(request.VehicleId, vehicle);
        await _campusAccess.EnsureCampusAsync(vehicle.CampusId, ModuleCode.Transport, AccessRight.Edit, cancellationToken);

        await TransportRules.EnsurePlateFreeAsync(_context, vehicle.CampusId, request.PlateNumber, cancellationToken, exceptVehicleId: vehicle.Id);
        await SetCrewAsync(vehicle, request, cancellationToken);

        if (request.SeatCapacity >= vehicle.SeatCapacity)
        {
            await SaveAsync(vehicle, request, cancellationToken);
            return;
        }

        await _context.ExecuteInTransactionAsync(async token =>
        {
            if (await TransportSeats.LockAndCountOpenAsync(_context, vehicle.Id, token) > request.SeatCapacity)
            {
                throw TransportRules.Invalid(nameof(request.SeatCapacity), ValidationMessages.TransportSeatsInUse);
            }

            return await SaveAsync(vehicle, request, token);
        }, cancellationToken);
    }

    /// <summary>
    /// Checks the clearances of a driver or conductor who is new to the vehicle. One who stays is not checked again, so a lapsed clearance
    /// does not stop someone correcting the plate; seating a student still refuses it.
    /// </summary>
    private async Task SetCrewAsync(Vehicle vehicle, UpdateVehicleCommand request, CancellationToken cancellationToken)
    {
        if (request.DriverId is not { } driver)
        {
            vehicle.ClearDriver();
        }
        else if (!await IsPersonAsync(vehicle.DriverUserDetailsId, driver, cancellationToken))
        {
            vehicle.AssignDriver(await VehicleCrewRules.ResolveClearedAsync(_context, _time, vehicle.SchoolId, driver, nameof(request.DriverId), cancellationToken));
        }

        if (request.ConductorId is not { } conductor)
        {
            vehicle.ClearConductor();
        }
        else if (!await IsPersonAsync(vehicle.ConductorUserDetailsId, conductor, cancellationToken))
        {
            vehicle.AssignConductor(await VehicleCrewRules.ResolveClearedAsync(_context, _time, vehicle.SchoolId, conductor, nameof(request.ConductorId), cancellationToken));
        }
    }

    private async Task<bool> IsPersonAsync(int? currentId, Guid personId, CancellationToken cancellationToken) =>
        currentId is not null && await _context.UserDetails.AnyAsync(u => u.Id == currentId && u.PublicId == personId, cancellationToken);

    private Task<int> SaveAsync(Vehicle vehicle, UpdateVehicleCommand request, CancellationToken cancellationToken)
    {
        vehicle.Update(request.PlateNumber, request.SeatCapacity, request.FitnessExpiry, request.InsuranceExpiry);
        return _context.SaveChangesAsync(cancellationToken);
    }
}
