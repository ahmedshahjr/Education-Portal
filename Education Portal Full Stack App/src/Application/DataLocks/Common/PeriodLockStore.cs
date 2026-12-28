using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.DataLocks.Common;

/// <summary>Finds or starts the lock row of one campus and section, and records history entries.</summary>
public static class PeriodLockStore
{
    public static async Task<PeriodLock> GetOrStartAsync(
        IApplicationDbContext context,
        int schoolId,
        int campusId,
        DataLockSection section,
        CancellationToken cancellationToken)
    {
        var existing = await context.PeriodLocks
            .SingleOrDefaultAsync(l => l.CampusId == campusId && l.Section == section, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var created = PeriodLock.Create(schoolId, campusId, section);
        context.PeriodLocks.Add(created);
        return created;
    }

    public static void Record(
        IApplicationDbContext context,
        PeriodLock periodLock,
        PeriodLockChangeKind kind,
        DateOnly? previousCutoff,
        DateOnly? newCutoff,
        string? reason,
        DateTimeOffset? expiresAt,
        string? actorId,
        DateTimeOffset at)
    {
        context.PeriodLockChanges.Add(PeriodLockChange.Record(
            periodLock.SchoolId,
            periodLock.CampusId,
            periodLock.Section,
            kind,
            previousCutoff,
            newCutoff,
            reason,
            expiresAt,
            actorId,
            at));
    }
}
