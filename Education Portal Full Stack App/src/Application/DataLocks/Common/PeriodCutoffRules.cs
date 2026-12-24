using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.AcademicCalendar.Common;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.DataLocks.Common;

/// <summary>The rules every cutoff change shares (EDP-6).</summary>
public static class PeriodCutoffRules
{
    /// <summary>
    /// Today in the school's country time zone, the day a cutoff is checked against (a cutoff is a day of the campus's own
    /// calendar). Throws when the cutoff is after it.
    /// </summary>
    public static async Task<DateOnly> EnsureNotInFutureAsync(
        IApplicationDbContext context,
        TimeProvider clock,
        int schoolId,
        DateOnly cutoffDate,
        CancellationToken cancellationToken)
    {
        var timeZoneId = await context.Schools.AsNoTracking()
            .Where(s => s.Id == schoolId)
            .Join(context.Countries.AsNoTracking(), s => s.CountryId, c => c.Id, (s, c) => c.TimeZoneId)
            .SingleOrDefaultAsync(cancellationToken);
        var today = DataLockRules.TodayIn(clock, timeZoneId);
        if (cutoffDate > today)
        {
            throw CalendarRules.Invalid("CutoffDate", ValidationMessages.DataLockCutoffInFuture);
        }

        return today;
    }
}
