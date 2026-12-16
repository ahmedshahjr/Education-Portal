using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.DataLocks.Common;

/// <summary>
/// The guard every date-sensitive write calls before it changes a row (EDP-6). A write dated on or before the cutoff of its
/// section on its campus is refused with <see cref="DataLockViolationException"/> unless a temporary unlock is active.
/// </summary>
public static class DataLockRules
{
    /// <summary>Throws when a write dated <paramref name="effectiveDate"/> falls inside a closed period of the campus.</summary>
    public static async Task EnsureOpenAsync(
        IApplicationDbContext context,
        TimeProvider clock,
        int campusId,
        DataLockSection section,
        DateOnly effectiveDate,
        CancellationToken cancellationToken)
    {
        var periodLock = await context.PeriodLocks
            .AsNoTracking()
            .SingleOrDefaultAsync(l => l.CampusId == campusId && l.Section == section, cancellationToken);

        if (periodLock is not null && periodLock.Blocks(effectiveDate, clock.GetUtcNow()))
        {
            throw new DataLockViolationException(section, periodLock.CutoffDate!.Value);
        }
    }

    /// <summary>Today's date, in UTC. Cutoffs are compared with it; a campus timezone is a later refinement.</summary>
    public static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
}
