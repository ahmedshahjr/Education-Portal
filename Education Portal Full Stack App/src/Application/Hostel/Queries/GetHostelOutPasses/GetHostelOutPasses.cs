using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Queries.GetHostelOutPasses;

/// <summary>One out-pass as the hostel screens show it. Names are staff's view of the boarder and guardian.</summary>
public sealed record HostelOutPassDto(
    Guid Id,
    string StudentName,
    string GuardianName,
    string Reason,
    OutPassStatus Status,
    DateTimeOffset OutAt,
    DateTimeOffset ExpectedReturnAt,
    DateTimeOffset? ConsentRecordedAt,
    DateTimeOffset? ReturnedAt,
    bool IsOverdue,
    string? Room);

/// <summary>Out-passes of the school's campuses the user may view, newest first. Needs the Hostel module and the View right.</summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.View)]
public record GetHostelOutPassesQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this campus. Optional; a campus the user may not view is refused.</summary>
    public Guid? CampusId { get; init; }

    /// <summary>Only passes in this state. Optional.</summary>
    public OutPassStatus? Status { get; init; }
}

public class GetHostelOutPassesQueryHandler
{
    /// <summary>The longest list returned; the screen filters by campus and state for more.</summary>
    public const int MaxRows = 200;

    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public GetHostelOutPassesQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider time)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
        _time = time;
    }

    public async Task<IReadOnlyList<HostelOutPassDto>> Handle(GetHostelOutPassesQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Hostel, AccessRight.View, cancellationToken))?.ToList();
        if (allowed is { Count: 0 })
        {
            return [];
        }

        var passes = _context.HostelOutPasses.AsNoTracking().Where(p => p.SchoolId == schoolId);
        if (allowed is not null)
        {
            passes = passes.Where(p => allowed.Contains(p.CampusId));
        }

        if (request.CampusId is { } campusPublicId)
        {
            var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Hostel, AccessRight.View, cancellationToken);
            passes = passes.Where(p => p.CampusId == campusId);
        }

        if (request.Status is { } status)
        {
            passes = passes.Where(p => p.Status == status);
        }

        var now = _time.GetUtcNow();
        return await (from p in passes
                      join s in _context.UserDetails.AsNoTracking() on p.StudentUserDetailsId equals s.Id
                      join g in _context.UserDetails.AsNoTracking() on p.GuardianUserDetailsId equals g.Id
                      orderby p.OutAt descending
                      select new HostelOutPassDto(
                          p.PublicId,
                          s.FirstName + " " + s.LastName,
                          g.FirstName + " " + g.LastName,
                          p.Reason,
                          p.Status,
                          p.OutAt,
                          p.ExpectedReturnAt,
                          p.ConsentRecordedAt,
                          p.ReturnedAt,
                          p.Status == OutPassStatus.Authorized && p.ExpectedReturnAt < now,
                          // The room the boarder holds now: building and room number.
                          (from a in _context.HostelBedAllocations
                           join r in _context.HostelRooms on a.RoomId equals r.Id
                           join b in _context.HostelBuildings on r.BuildingId equals b.Id
                           where a.StudentUserDetailsId == p.StudentUserDetailsId && a.EndedOn == null
                           select b.Name + " " + r.RoomNumber).FirstOrDefault()))
            .Take(MaxRows)
            .ToListAsync(cancellationToken);
    }
}
