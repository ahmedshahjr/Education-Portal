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
        var periodLock = await FindLockAsync(context, campusId, section, effectiveDate, clock, cancellationToken);
        if (periodLock is not null)
        {
            throw new DataLockViolationException(section, periodLock.CutoffDate!.Value);
        }
    }

    /// <summary>
    /// Throws when any day from <paramref name="start"/> to <paramref name="end"/> (both inclusive) falls inside a closed period
    /// of the campus. The lock row is read once and every day is tested with the same rule as <see cref="EnsureOpenAsync"/>.
    /// </summary>
    public static async Task EnsureOpenRangeAsync(
        IApplicationDbContext context,
        TimeProvider clock,
        int campusId,
        DataLockSection section,
        DateOnly start,
        DateOnly end,
        CancellationToken cancellationToken)
    {
        var periodLock = await context.PeriodLocks
            .AsNoTracking()
            .SingleOrDefaultAsync(l => l.CampusId == campusId && l.Section == section, cancellationToken);
        if (periodLock is null)
        {
            return;
        }

        var now = clock.GetUtcNow();
        for (var day = start; day <= end; day = day.AddDays(1))
        {
            if (periodLock.Blocks(day, now))
            {
                throw new DataLockViolationException(section, periodLock.CutoffDate!.Value);
            }
        }
    }

    /// <summary>
    /// The same test as <see cref="EnsureOpenAsync"/> without the exception, for a caller that records the refusal instead
    /// (the campus sync, EDP-69).
    /// </summary>
    public static async Task<bool> IsOpenAsync(
        IApplicationDbContext context,
        TimeProvider clock,
        int campusId,
        DataLockSection section,
        DateOnly effectiveDate,
        CancellationToken cancellationToken) =>
        await FindLockAsync(context, campusId, section, effectiveDate, clock, cancellationToken) is null;

    private static async Task<PeriodLock?> FindLockAsync(
        IApplicationDbContext context,
        int campusId,
        DataLockSection section,
        DateOnly effectiveDate,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var periodLock = await context.PeriodLocks
            .AsNoTracking()
            .SingleOrDefaultAsync(l => l.CampusId == campusId && l.Section == section, cancellationToken);

        return periodLock is not null && periodLock.Blocks(effectiveDate, clock.GetUtcNow()) ? periodLock : null;
    }

    /// <summary>Today's date, in UTC. Cutoffs are compared with it; a campus timezone is a later refinement.</summary>
    public static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

    /// <summary>
    /// The date today in an IANA time zone, such as the campus's country zone (EDP-6). Falls back to UTC when the zone is unknown,
    /// so a cutoff is never refused for a bad zone name.
    /// </summary>
    public static DateOnly TodayIn(TimeProvider clock, string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
        {
            return Today(clock);
        }

        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
    }
}
