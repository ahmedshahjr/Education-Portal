using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Transport.Commands.RecordBoarding;

/// <summary>
/// Logs that a student with an open seat on a route got on or off the vehicle (EDP-71). Needs the Transport module and the Create right on
/// the route's campus.
/// </summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.Create)]
public record RecordBoardingCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid RouteId { get; init; }

    /// <summary>The seat's public id, as the route's seat list returns it.</summary>
    public Guid AllocationId { get; init; }

    public BoardingKind Kind { get; init; }
}

public class RecordBoardingCommandValidator : AbstractValidator<RecordBoardingCommand>
{
    public RecordBoardingCommandValidator()
    {
        RuleFor(c => c.RouteId).NotEmpty();
        RuleFor(c => c.AllocationId).NotEmpty();
        RuleFor(c => c.Kind).IsInEnum();
    }
}

public class RecordBoardingCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public RecordBoardingCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider time)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _time = time;
    }

    public async Task<Guid> Handle(RecordBoardingCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var route = await _context.TransportRoutes.AsNoTracking()
            .FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RouteId, cancellationToken);
        Guard.Against.NotFound(request.RouteId, route);
        await _campusAccess.EnsureCampusAsync(route.CampusId, ModuleCode.Transport, AccessRight.Create, cancellationToken);

        // Only an open seat on this route can be logged against: an ended or foreign seat is not found.
        var seat = await _context.StudentTransportAllocations.AsNoTracking().FirstOrDefaultAsync(
            a => a.SchoolId == schoolId && a.RouteId == route.Id && a.PublicId == request.AllocationId && a.EndedOn == null, cancellationToken);
        Guard.Against.NotFound(request.AllocationId, seat);

        // One boarding and one drop-off per seat a day: a second tap for the same movement is refused, not logged twice.
        var now = _time.GetUtcNow();
        var startOfDay = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        var alreadyLogged = await _context.StudentBoardingEvents.AsNoTracking().AnyAsync(
            e => e.SchoolId == schoolId && e.AllocationId == seat.Id && e.Kind == request.Kind && e.RecordedAt >= startOfDay && e.RecordedAt < startOfDay.AddDays(1),
            cancellationToken);
        if (alreadyLogged)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Kind), ValidationMessages.BoardingAlreadyLogged)]);
        }

        var logged = StudentBoardingEvent.Create(schoolId, route.CampusId, route.Id, seat.Id, seat.StudentUserDetailsId, request.Kind, now);
        _context.StudentBoardingEvents.Add(logged);
        await _context.SaveChangesAsync(cancellationToken);
        return logged.PublicId;
    }
}
