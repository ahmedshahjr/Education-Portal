using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Ardalis.GuardClauses;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Queries.GetHostelRollCall;

/// <summary>
/// Lists the open beds of a room with today's roll call mark (EDP-72, EDP-89), so the warden can see who is still to be marked. Needs the
/// Hostel module and the View right on the room's campus.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.View)]
public record GetHostelRollCallQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The room's public id.</summary>
    public Guid RoomId { get; init; }
}

public class GetHostelRollCallQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public GetHostelRollCallQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _time = time;
    }

    public async Task<IReadOnlyList<HostelRollCallRowDto>> Handle(GetHostelRollCallQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var room = await _context.HostelRooms.AsNoTracking()
            .FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RoomId, cancellationToken);
        Guard.Against.NotFound(request.RoomId, room);
        await _campusAccess.EnsureCampusAsync(room.CampusId, ModuleCode.Hostel, AccessRight.View, cancellationToken);

        var today = DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
        var beds = await _context.HostelBedAllocations.AsNoTracking()
            .Where(a => a.SchoolId == schoolId && a.RoomId == room.Id && a.EndedOn == null)
            .Join(_context.UserDetails, a => a.StudentUserDetailsId, u => u.Id, (a, u) => new { a.Id, a.PublicId, StudentId = u.PublicId, Name = u.FirstName + " " + u.LastName })
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        var marks = await _context.HostelRollCallEntries.AsNoTracking()
            .Where(e => e.SchoolId == schoolId && e.RollCallDate == today && e.RoomId == room.Id)
            .ToDictionaryAsync(e => e.AllocationId, e => e.Present, cancellationToken);

        return beds
            .Select(b => new HostelRollCallRowDto(
                b.PublicId,
                b.StudentId,
                b.Name,
                marks.TryGetValue(b.Id, out var present) ? present : null))
            .ToList();
    }
}
