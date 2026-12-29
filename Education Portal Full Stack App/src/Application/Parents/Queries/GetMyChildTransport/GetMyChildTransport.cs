using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Parents.Queries.GetMyChildTransport;

/// <summary>A child's seat on a school route. <see cref="PlateNumber"/> is null while no vehicle is on the route.</summary>
public sealed record MyChildTransportDto(string RouteName, string StopName, TimeOnly PickupTime, string? PlateNumber, TimeOnly? DropOffTime);

/// <summary>
/// The open transport seat of one linked child (EDP-71), empty when the child has none. The parent must be linked to the child with
/// academic notices on; any other child is refused with 403. Read only. Needs the Transport module. No right in it is asked for,
/// because a parent holds none: the link to the child is what allows the read.
/// </summary>
[Authorize(Module = ModuleCode.Transport)]
public record GetMyChildTransportQuery
{
    public Guid StudentId { get; init; }
}

public class GetMyChildTransportQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyChildTransportQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<MyChildTransportDto>> Handle(GetMyChildTransportQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        await ParentChildren.RequireAcademicLinkAsync(_context, parentId, studentId, cancellationToken);

        return await (
            from seat in _context.StudentTransportAllocations.AsNoTracking()
            join route in _context.TransportRoutes.AsNoTracking() on seat.RouteId equals route.Id
            join stop in _context.RouteStops.AsNoTracking() on seat.RouteStopId equals stop.Id
            where seat.StudentUserDetailsId == studentId && seat.EndedOn == null
            select new MyChildTransportDto(
                route.Name,
                stop.Name,
                stop.PickupTime,
                _context.Vehicles.Where(v => v.Id == route.VehicleId).Select(v => v.PlateNumber).FirstOrDefault(),
                stop.DropOffTime))
            .ToListAsync(cancellationToken);
    }
}
