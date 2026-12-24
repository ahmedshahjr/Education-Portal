using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Transport.Queries.GetRouteBoardings;

/// <summary>One logged boarding or drop-off: the seat it was logged against, the student's name, the kind and when it was logged.</summary>
public sealed record RouteBoardingDto(Guid Id, Guid AllocationId, string StudentName, BoardingKind Kind, DateTimeOffset RecordedAt);

/// <summary>
/// The boardings and drop-offs logged on a route for one day, oldest first (EDP-71). The day is in UTC; without one, today. Needs the
/// Transport module and the View right on the route's campus.
/// </summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.View)]
public record GetRouteBoardingsQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid RouteId { get; init; }

    /// <summary>The UTC day to list, or null for today.</summary>
    public DateOnly? Day { get; init; }
}

public class GetRouteBoardingsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public GetRouteBoardingsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider time)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _time = time;
    }

    public async Task<IReadOnlyList<RouteBoardingDto>> Handle(GetRouteBoardingsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var route = await _context.TransportRoutes.AsNoTracking()
            .FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RouteId, cancellationToken);
        Guard.Against.NotFound(request.RouteId, route);
        await _campusAccess.EnsureCampusAsync(route.CampusId, ModuleCode.Transport, AccessRight.View, cancellationToken);

        var day = request.Day ?? DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
        var start = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var end = start.AddDays(1);

        return await (
            from e in _context.StudentBoardingEvents.AsNoTracking()
            join a in _context.StudentTransportAllocations.AsNoTracking() on e.AllocationId equals a.Id
            join u in _context.UserDetails.AsNoTracking() on e.StudentUserDetailsId equals u.Id
            where e.RouteId == route.Id && e.RecordedAt >= start && e.RecordedAt < end
            orderby e.RecordedAt, e.Id
            select new RouteBoardingDto(e.PublicId, a.PublicId, u.FirstName + " " + u.LastName, e.Kind, e.RecordedAt))
            .ToListAsync(cancellationToken);
    }
}
