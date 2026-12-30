using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Commands.ApproveRouteChanges;

/// <summary>
/// Approves the waiting changes of a route, its stops, fees and vehicle (EDP-90). The changes already apply; this is the
/// second person's sign-off. Whoever made one of them cannot approve. Needs the Approve right on the route's campus.
/// </summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.Approve)]
public record ApproveRouteChangesCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid RouteId { get; init; }

    /// <summary>The change number the approver saw. A route changed since then is refused.</summary>
    public int ChangeNumber { get; init; }
}

public class ApproveRouteChangesCommandValidator : AbstractValidator<ApproveRouteChangesCommand>
{
    public ApproveRouteChangesCommandValidator()
    {
        RuleFor(c => c.RouteId).NotEmpty();
    }
}

public class ApproveRouteChangesCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public ApproveRouteChangesCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        ICurrentTenant tenant,
        IUser user,
        TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(ApproveRouteChangesCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var route = await _context.TransportRoutes.FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RouteId, cancellationToken);
        Guard.Against.NotFound(request.RouteId, route);
        await _campusAccess.EnsureCampusAsync(route.CampusId, ModuleCode.Transport, AccessRight.Approve, cancellationToken);

        var approver = TransportRules.RequireUser(_user);
        if (route.PendingChangedBy.Contains(approver))
        {
            throw new ForbiddenAccessException();
        }

        if (route.PendingSince is null)
        {
            throw TransportRules.Invalid("RouteId", ValidationMessages.TransportNothingToApprove);
        }

        if (route.ChangeNumber != request.ChangeNumber)
        {
            throw TransportRules.Invalid("RouteId", ValidationMessages.TransportRouteChanged);
        }

        route.ApproveChanges(approver, _clock.GetUtcNow());
        await TransportRules.SaveRouteChangeAsync(_context, cancellationToken);
    }
}
