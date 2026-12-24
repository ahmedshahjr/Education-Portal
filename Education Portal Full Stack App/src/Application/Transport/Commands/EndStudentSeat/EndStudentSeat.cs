using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Transport.Commands.EndStudentSeat;

/// <summary>
/// Ends a student's open seat on a route (EDP-71). The seat frees up for another student and stops being billed from the next billing period.
/// Needs the Transport module and the Delete right on the route's campus.
/// </summary>
[Authorize(Module = ModuleCode.Transport, Right = AccessRight.Delete)]
public record EndStudentSeatCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid RouteId { get; init; }

    /// <summary>The seat's public id, as the route's seat list returns it.</summary>
    public Guid AllocationId { get; init; }
}

public class EndStudentSeatCommandValidator : AbstractValidator<EndStudentSeatCommand>
{
    public EndStudentSeatCommandValidator()
    {
        RuleFor(c => c.RouteId).NotEmpty();
        RuleFor(c => c.AllocationId).NotEmpty();
    }
}

public class EndStudentSeatCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public EndStudentSeatCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider time)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _time = time;
    }

    public async Task Handle(EndStudentSeatCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var route = await _context.TransportRoutes.AsNoTracking().FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RouteId, cancellationToken);
        Guard.Against.NotFound(request.RouteId, route);
        await _campusAccess.EnsureCampusAsync(route.CampusId, ModuleCode.Transport, AccessRight.Delete, cancellationToken);

        var seat = await _context.StudentTransportAllocations.FirstOrDefaultAsync(
            a => a.SchoolId == schoolId && a.RouteId == route.Id && a.PublicId == request.AllocationId && a.EndedOn == null, cancellationToken);
        Guard.Against.NotFound(request.AllocationId, seat);

        seat.End(DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime));
        await _context.SaveChangesAsync(cancellationToken);
    }
}
