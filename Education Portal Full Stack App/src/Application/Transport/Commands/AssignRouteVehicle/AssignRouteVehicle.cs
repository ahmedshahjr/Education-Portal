using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Commands.AssignRouteVehicle;

/// <summary>Sets the vehicle that runs a route. The vehicle must be on the route's campus. Needs the Transport module and the Edit right.</summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.Edit)]
public record AssignRouteVehicleCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid RouteId { get; init; }

    public Guid VehicleId { get; init; }
}

public class AssignRouteVehicleCommandValidator : AbstractValidator<AssignRouteVehicleCommand>
{
    public AssignRouteVehicleCommandValidator()
    {
        RuleFor(a => a.RouteId).NotEmpty();
        RuleFor(a => a.VehicleId).NotEmpty();
    }
}

public class AssignRouteVehicleCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public AssignRouteVehicleCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IUser user, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(AssignRouteVehicleCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var route = await _context.TransportRoutes.FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RouteId, cancellationToken);
        Guard.Against.NotFound(request.RouteId, route);
        await _campusAccess.EnsureCampusAsync(route.CampusId, ModuleCode.Transport, AccessRight.Edit, cancellationToken);

        var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.SchoolId == schoolId && v.PublicId == request.VehicleId, cancellationToken);
        Guard.Against.NotFound(request.VehicleId, vehicle);
        if (vehicle.CampusId != route.CampusId)
        {
            throw TransportRules.Invalid("VehicleId", ValidationMessages.TransportVehicleNotOnCampus);
        }

        if (route.VehicleId != vehicle.Id)
        {
            route.AssignVehicle(vehicle.Id);
            route.RecordChange(TransportRules.RequireUser(_user), _clock.GetUtcNow());
        }

        await TransportRules.SaveRouteChangeAsync(_context, cancellationToken);
    }
}
