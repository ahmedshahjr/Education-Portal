using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.DataLocks.Queries.GetPeriodLocks;

/// <summary>
/// Lists every section of one campus with its cutoff and any active temporary unlock (EDP-6). A section never set shows no
/// cutoff. Needs the View right on the Period data locks module and the campus.
/// </summary>
[Authorize(Module = ModuleCode.DataLocks, Right = AccessRight.View)]
public record GetPeriodLocksQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus's public id. Required: locks are campus-scoped.</summary>
    public Guid CampusId { get; init; }
}

public class GetPeriodLocksQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _clock;

    public GetPeriodLocksQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _clock = clock;
    }

    public async Task<IReadOnlyList<PeriodLockDto>> Handle(GetPeriodLocksQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.DataLocks, AccessRight.View, cancellationToken);

        var locks = await _context.PeriodLocks
            .AsNoTracking()
            .Where(l => l.CampusId == campusId)
            .ToDictionaryAsync(l => l.Section, cancellationToken);
        var now = _clock.GetUtcNow();

        // The newest change of each section gives the last updated by and at. The history of one campus is short
        // (one row per cutoff change or unlock), so the newest rows are picked in memory.
        var changes = await _context.PeriodLockChanges
            .AsNoTracking()
            .Where(c => c.CampusId == campusId)
            .Select(c => new { c.Section, c.ActorId, c.At })
            .ToListAsync(cancellationToken);
        var latestChange = changes
            .GroupBy(c => c.Section)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.At).First());

        return Enum.GetValues<DataLockSection>()
            .Select(section =>
            {
                var hasChange = latestChange.TryGetValue(section, out var change);
                var lastBy = hasChange ? change!.ActorId : null;
                var lastAt = hasChange ? change!.At : (DateTimeOffset?)null;

                if (!locks.TryGetValue(section, out var periodLock))
                {
                    return new PeriodLockDto(section, null, false, null, null, lastBy, lastAt);
                }

                var unlocked = periodLock.IsUnlocked(now);
                return new PeriodLockDto(section, periodLock.CutoffDate, unlocked, unlocked ? periodLock.UnlockedUntil : null, unlocked ? periodLock.UnlockReason : null, lastBy, lastAt);
            })
            .ToList();
    }
}
