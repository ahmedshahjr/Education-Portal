using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>
/// Closes the payroll period of a campus when a run is approved (EDP-59, EDP-6): the HR payroll cutoff moves to the last day
/// of the billing month, or to today while the month is still running. It never moves backwards, and a run approved before its
/// month starts closes nothing, because a cutoff cannot be in the future. The change is saved by the caller, with the approval.
/// </summary>
public static class PayrollPeriodClose
{
    /// <summary>The lock that moved, or <c>null</c> when the period needed no change.</summary>
    public static async Task<PeriodLock?> ApplyAsync(
        IApplicationDbContext context,
        TimeProvider clock,
        PayrollRun run,
        string actorId,
        CancellationToken cancellationToken)
    {
        var timeZoneId = await context.Schools.AsNoTracking()
            .Where(s => s.Id == run.SchoolId)
            .Join(context.Countries.AsNoTracking(), s => s.CountryId, c => c.Id, (s, c) => c.TimeZoneId)
            .SingleOrDefaultAsync(cancellationToken);
        var today = DataLockRules.TodayIn(clock, timeZoneId);
        if (run.BillingMonth > today)
        {
            return null;
        }

        var monthEnd = run.BillingMonth.AddMonths(1).AddDays(-1);
        var cutoff = monthEnd < today ? monthEnd : today;
        var periodLock = await PeriodLockStore.GetOrStartAsync(context, run.SchoolId, run.CampusId, DataLockSection.HrPayrollRuns, cancellationToken);
        var previous = periodLock.CutoffDate;
        if (previous >= cutoff)
        {
            return null;
        }

        periodLock.SetCutoff(cutoff, today);
        PeriodLockStore.Record(context, periodLock, PeriodLockChangeKind.CutoffChanged, previous, cutoff, reason: null, expiresAt: null, actorId, clock.GetUtcNow());
        return periodLock;
    }
}
