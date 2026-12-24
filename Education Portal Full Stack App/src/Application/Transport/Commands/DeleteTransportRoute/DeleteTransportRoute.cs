using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Commands.DeleteTransportRoute;

/// <summary>
/// Deletes an unused route with its stops. A route that has any student allocation or delay record is refused, so no student's
/// seat or history is lost. Needs the Transport module and the Delete right on the route's campus.
/// </summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.Delete)]
public record DeleteTransportRouteCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The route's public id.</summary>
    public Guid RouteId { get; init; }
}

public class DeleteTransportRouteCommandValidator : AbstractValidator<DeleteTransportRouteCommand>
{
    public DeleteTransportRouteCommandValidator()
    {
        RuleFor(r => r.RouteId).NotEmpty();
    }
}

public class DeleteTransportRouteCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public DeleteTransportRouteCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task Handle(DeleteTransportRouteCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var route = await _context.TransportRoutes.FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RouteId, cancellationToken);
        Guard.Against.NotFound(request.RouteId, route);
        await _campusAccess.EnsureCampusAsync(route.CampusId, ModuleCode.Transport, AccessRight.Delete, cancellationToken);

        var inUse = await _context.StudentTransportAllocations.AnyAsync(a => a.RouteId == route.Id, cancellationToken)
            || await _context.RouteDelays.AnyAsync(d => d.RouteId == route.Id, cancellationToken);
        if (inUse)
        {
            throw TransportRules.Invalid("Route", ValidationMessages.TransportRouteInUse);
        }

        var stops = await _context.RouteStops.Where(s => s.RouteId == route.Id).ToListAsync(cancellationToken);
        _context.RouteStops.RemoveRange(stops);
        _context.TransportRoutes.Remove(route);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
