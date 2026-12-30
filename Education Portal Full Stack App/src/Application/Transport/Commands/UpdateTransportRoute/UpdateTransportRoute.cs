using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Commands.UpdateTransportRoute;

/// <summary>Renames a transport route. Names stay unique per campus. Needs the Transport module and the Edit right on the route's campus.</summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.Edit)]
public record UpdateTransportRouteCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The route's public id.</summary>
    public Guid RouteId { get; init; }

    public string Name { get; init; } = string.Empty;
}

public class UpdateTransportRouteCommandValidator : AbstractValidator<UpdateTransportRouteCommand>
{
    public UpdateTransportRouteCommandValidator()
    {
        RuleFor(r => r.RouteId).NotEmpty();
        TransportRules.RouteName(this, r => r.Name);
    }
}

public class UpdateTransportRouteCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public UpdateTransportRouteCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IUser user, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(UpdateTransportRouteCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var route = await _context.TransportRoutes.FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RouteId, cancellationToken);
        Guard.Against.NotFound(request.RouteId, route);
        await _campusAccess.EnsureCampusAsync(route.CampusId, ModuleCode.Transport, AccessRight.Edit, cancellationToken);

        var newName = request.Name.Trim();
        if (newName != route.Name)
        {
            await TransportRules.EnsureRouteNameFreeAsync(_context, route.CampusId, newName, cancellationToken);
        }

        if (newName != route.Name)
        {
            route.Rename(newName);
            route.RecordChange(TransportRules.RequireUser(_user), _clock.GetUtcNow());
        }

        await TransportRules.SaveRouteChangeAsync(_context, cancellationToken);
    }
}
