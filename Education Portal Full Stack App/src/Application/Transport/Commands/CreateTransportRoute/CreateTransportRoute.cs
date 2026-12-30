using EducationPortal.Application.Common.Models;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Commands.CreateTransportRoute;

/// <summary>Adds a transport route to a campus of the school. Names are unique per campus. Needs the Transport module and the Create right.</summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.Create)]
public record CreateTransportRouteCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid CampusId { get; init; }

    public string Name { get; init; } = string.Empty;
}

public class CreateTransportRouteCommandValidator : AbstractValidator<CreateTransportRouteCommand>
{
    public CreateTransportRouteCommandValidator()
    {
        RuleFor(r => r.CampusId).NotEmpty();
        TransportRules.RouteName(this, r => r.Name);
    }
}

public class CreateTransportRouteCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public CreateTransportRouteCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IUser user, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _user = user;
        _clock = clock;
    }

    public async Task<Guid> Handle(CreateTransportRouteCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Transport, AccessRight.Create, cancellationToken);

        await TransportRules.EnsureRouteNameFreeAsync(_context, campusId, request.Name, cancellationToken);

        var route = TransportRoute.Create(schoolId, campusId, request.Name);
        route.RecordChange(TransportRules.RequireUser(_user), _clock.GetUtcNow());
        _context.TransportRoutes.Add(route);
        await _context.SaveChangesAsync(cancellationToken);

        return route.PublicId;
    }
}
