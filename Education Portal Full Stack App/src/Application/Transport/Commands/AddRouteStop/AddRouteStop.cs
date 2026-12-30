using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Transport.Commands.AddRouteStop;

/// <summary>Adds a pickup stop to a route. Each order position is used once per route. Needs the Transport module and the Create right.</summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.Create)]
public record AddRouteStopCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid RouteId { get; init; }

    public string Name { get; init; } = string.Empty;

    public TimeOnly PickupTime { get; init; }

    /// <summary>When the bus returns students to this stop. Optional.</summary>
    public TimeOnly? DropOffTime { get; init; }

    public int Sequence { get; init; }

    /// <summary>The monthly fee for a seat at this stop. Zero (the default) means no transport charge.</summary>
    public decimal MonthlyFee { get; init; }
}

public class AddRouteStopCommandValidator : AbstractValidator<AddRouteStopCommand>
{
    public AddRouteStopCommandValidator()
    {
        RuleFor(s => s.RouteId).NotEmpty();
        RuleFor(s => s.Name).NotEmpty().MaximumLength(RouteStop.NameMaxLength).OverridePropertyName("Name");
        RuleFor(s => s.Sequence).InclusiveBetween(1, RouteStop.MaxSequence).OverridePropertyName("Sequence");
        RuleFor(s => s.MonthlyFee).InclusiveBetween(0, RouteStop.MaxMonthlyFee).OverridePropertyName("MonthlyFee");
    }
}

public class AddRouteStopCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public AddRouteStopCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, IUser user, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _user = user;
        _clock = clock;
    }

    public async Task<Guid> Handle(AddRouteStopCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var route = await _context.TransportRoutes.FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RouteId, cancellationToken);
        Guard.Against.NotFound(request.RouteId, route);
        await _campusAccess.EnsureCampusAsync(route.CampusId, ModuleCode.Transport, AccessRight.Create, cancellationToken);

        if (await _context.RouteStops.AnyAsync(s => s.RouteId == route.Id && s.Sequence == request.Sequence, cancellationToken))
        {
            throw TransportRules.Invalid("Sequence", ValidationMessages.TransportStopOrderTaken);
        }

        var stop = RouteStop.Create(schoolId, route.CampusId, route.Id, request.Name, request.PickupTime, request.Sequence, request.MonthlyFee, request.DropOffTime);
        _context.RouteStops.Add(stop);
        route.RecordChange(TransportRules.RequireUser(_user), _clock.GetUtcNow());
        await TransportRules.SaveRouteChangeAsync(_context, cancellationToken);

        return stop.PublicId;
    }
}
