using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Sync.Queries.GetSyncStatus;

/// <summary>
/// The sync status of a campus (EDP-69): when it last pushed and pulled, and its recent batches, newest first, read from the
/// batch log. Needs the OfflineSync module with the View right on the campus; another school's campus is not found.
/// </summary>
[Authorize(Module = ModuleCode.OfflineSync, Right = AccessRight.View)]
public record GetSyncStatusQuery
{
    /// <summary>The campus's public id.</summary>
    public Guid CampusId { get; init; }
}

/// <summary>One logged batch or pull. Counts only; no amounts or personal data.</summary>
public record SyncBatchSummaryDto(DateTimeOffset At, SyncDirection Direction, int OperationCount, int AppliedCount, int ConflictCount, int RejectedCount);

public record SyncStatusDto(DateTimeOffset? LastPushAt, DateTimeOffset? LastPullAt, IReadOnlyList<SyncBatchSummaryDto> RecentBatches);

public class GetSyncStatusQueryValidator : AbstractValidator<GetSyncStatusQuery>
{
    public GetSyncStatusQueryValidator()
    {
        RuleFor(q => q.CampusId).NotEqual(Guid.Empty).WithMessage(_ => ValidationMessages.SyncIdRequired);
    }
}

public class GetSyncStatusQueryHandler
{
    /// <summary>The most recent batches one request returns.</summary>
    public const int MaxRecentBatches = 20;

    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetSyncStatusQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<SyncStatusDto> Handle(GetSyncStatusQuery request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.OfflineSync, AccessRight.View, cancellationToken);

        var logs = _context.SyncBatchLogs.Where(l => l.CampusId == campusId);
        var lastPush = await logs.Where(l => l.Direction == SyncDirection.Push).MaxAsync(l => (DateTimeOffset?)l.Created, cancellationToken);
        var lastPull = await logs.Where(l => l.Direction == SyncDirection.Pull).MaxAsync(l => (DateTimeOffset?)l.Created, cancellationToken);
        var recent = await logs
            .OrderByDescending(l => l.Created)
            .ThenByDescending(l => l.Id)
            .Take(MaxRecentBatches)
            .Select(l => new SyncBatchSummaryDto(l.Created, l.Direction, l.OperationCount, l.AppliedCount, l.ConflictCount, l.RejectedCount))
            .ToListAsync(cancellationToken);

        return new SyncStatusDto(lastPush, lastPull, recent);
    }
}
