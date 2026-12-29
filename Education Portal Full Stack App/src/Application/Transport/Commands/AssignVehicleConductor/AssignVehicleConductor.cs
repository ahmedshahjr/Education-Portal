using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Transport.Commands.AssignVehicleConductor;

/// <summary>
/// Sets the conductor of a vehicle (EDP-71). A conductor rides with the children, so the same HR clearances as the driver are required:
/// a verified, unexpired police clearance and driving licence, otherwise the request is refused with <c>CLEARANCE_REQUIRED</c>.
/// Needs the Transport module and the Edit right.
/// </summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.Edit)]
public record AssignVehicleConductorCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid VehicleId { get; init; }

    /// <summary>The conductor's person id, as the staff directory returns it.</summary>
    public Guid ConductorId { get; init; }
}

public class AssignVehicleConductorCommandValidator : AbstractValidator<AssignVehicleConductorCommand>
{
    public AssignVehicleConductorCommandValidator()
    {
        RuleFor(a => a.VehicleId).NotEmpty();
        RuleFor(a => a.ConductorId).NotEmpty();
    }
}

public class AssignVehicleConductorCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public AssignVehicleConductorCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _time = time;
    }

    public async Task Handle(AssignVehicleConductorCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.SchoolId == schoolId && v.PublicId == request.VehicleId, cancellationToken);
        Guard.Against.NotFound(request.VehicleId, vehicle);
        await _campusAccess.EnsureCampusAsync(vehicle.CampusId, ModuleCode.Transport, AccessRight.Edit, cancellationToken);

        var conductor = await _context.UserDetails.FirstOrDefaultAsync(u => u.SchoolId == schoolId && u.PublicId == request.ConductorId, cancellationToken);
        Guard.Against.NotFound(request.ConductorId, conductor);

        await StaffClearanceRules.EnsureClearedAsync(_context, _time, conductor.Id, ClearanceType.DrivingLicence, cancellationToken);
        await StaffClearanceRules.EnsureClearedAsync(_context, _time, conductor.Id, ClearanceType.PoliceClearance, cancellationToken);
        await StaffClearanceRules.EnsureRequiredForSchoolAsync(_context, _time, schoolId, conductor.Id, cancellationToken);

        vehicle.AssignConductor(conductor.Id);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
