using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.DataLocks.Queries.GetPeriodLockHistory;

/// <summary>The history of cutoff changes, temporary unlocks and relocks of one campus, newest first (EDP-6). Read only.</summary>
[Authorize(Module = ModuleCode.DataLocks, Right = AccessRight.View)]
public record GetPeriodLockHistoryQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus's public id.</summary>
    public Guid CampusId { get; init; }

    /// <summary>Only the history of this section, or <c>null</c> for every section of the campus.</summary>
    public DataLockSection? Section { get; init; }
}

public class GetPeriodLockHistoryQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetPeriodLockHistoryQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<PeriodLockChangeDto>> Handle(GetPeriodLockHistoryQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.DataLocks, AccessRight.View, cancellationToken);

        var changes = _context.PeriodLockChanges.AsNoTracking().Where(c => c.CampusId == campusId);
        if (request.Section is { } section)
        {
            changes = changes.Where(c => c.Section == section);
        }

        return await changes
            .OrderByDescending(c => c.At)
            .Select(c => new PeriodLockChangeDto(c.Section, c.Kind, c.PreviousCutoff, c.NewCutoff, c.Reason, c.ExpiresAt, c.ActorId, c.At))
            .ToListAsync(cancellationToken);
    }
}
