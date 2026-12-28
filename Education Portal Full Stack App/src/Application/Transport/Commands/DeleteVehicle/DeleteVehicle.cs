using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Commands.DeleteVehicle;

/// <summary>
/// Deletes an unused vehicle. A vehicle that is assigned to any route is refused, so no route loses its vehicle by accident.
/// Needs the Transport module and the Delete right on the vehicle's campus.
/// </summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.Delete)]
public record DeleteVehicleCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The vehicle's public id.</summary>
    public Guid VehicleId { get; init; }
}

public class DeleteVehicleCommandValidator : AbstractValidator<DeleteVehicleCommand>
{
    public DeleteVehicleCommandValidator()
    {
        RuleFor(v => v.VehicleId).NotEmpty();
    }
}

public class DeleteVehicleCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public DeleteVehicleCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task Handle(DeleteVehicleCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.SchoolId == schoolId && v.PublicId == request.VehicleId, cancellationToken);
        Guard.Against.NotFound(request.VehicleId, vehicle);
        await _campusAccess.EnsureCampusAsync(vehicle.CampusId, ModuleCode.Transport, AccessRight.Delete, cancellationToken);

        var assigned = await _context.TransportRoutes.AnyAsync(r => r.VehicleId == vehicle.Id, cancellationToken);
        if (assigned)
        {
            throw TransportRules.Invalid("Vehicle", ValidationMessages.TransportVehicleInUse);
        }

        _context.Vehicles.Remove(vehicle);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
