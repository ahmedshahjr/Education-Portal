using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Ardalis.GuardClauses;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Queries.GetHostelBedAllocations;

/// <summary>
/// Lists the beds of one room, or of every room the user may see: open beds first, then the history by start date. Needs the
/// Hostel module and the View right. Beds on campuses the user may not see are left out.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.View)]
public record GetHostelBedAllocationsQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this room's beds, or every room's when left out.</summary>
    public Guid? RoomId { get; init; }
}

public class GetHostelBedAllocationsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetHostelBedAllocationsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<HostelBedAllocationDto>> Handle(GetHostelBedAllocationsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        int? roomId = null;
        if (request.RoomId is { } roomPublicId)
        {
            var room = await _context.HostelRooms.FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == roomPublicId, cancellationToken);
            Guard.Against.NotFound(roomPublicId, room);
            await _campusAccess.EnsureCampusAsync(room.CampusId, ModuleCode.Hostel, AccessRight.View, cancellationToken);
            roomId = room.Id;
        }

        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Hostel, AccessRight.View, cancellationToken);
        return await _context.HostelBedAllocations
            .AsNoTracking()
            .Where(a => a.SchoolId == schoolId && (roomId == null || a.RoomId == roomId))
            .Where(a => allowed == null || allowed.Contains(a.CampusId))
            .Join(_context.HostelRooms, a => a.RoomId, r => r.Id, (a, r) => new { Allocation = a, RoomPublicId = r.PublicId })
            .Join(_context.UserDetails, x => x.Allocation.StudentUserDetailsId, u => u.Id, (x, u) => new { x.Allocation, x.RoomPublicId, StudentPublicId = u.PublicId })
            .OrderBy(x => x.Allocation.EndedOn == null ? 0 : 1)
            .ThenByDescending(x => x.Allocation.StartedOn)
            .Select(x => new HostelBedAllocationDto(x.Allocation.PublicId, x.RoomPublicId, x.StudentPublicId, x.Allocation.StartedOn, x.Allocation.EndedOn, x.Allocation.EndReason))
            .ToListAsync(cancellationToken);
    }
}
