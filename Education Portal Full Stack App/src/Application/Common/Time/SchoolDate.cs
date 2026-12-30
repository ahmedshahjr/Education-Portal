using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.DataLocks.Common;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Common.Time;

/// <summary>The calendar date of a school, in the time zone of its country (a campus has no zone of its own).</summary>
public static class SchoolDate
{
    /// <summary>Today's date in the school's country time zone (UTC when the school has no zone).</summary>
    public static async Task<DateOnly> TodayAsync(IApplicationDbContext context, TimeProvider clock, int schoolId, CancellationToken cancellationToken)
    {
        var timeZoneId = await context.Schools.AsNoTracking()
            .Where(s => s.Id == schoolId)
            .Join(context.Countries.AsNoTracking(), s => s.CountryId, c => c.Id, (s, c) => c.TimeZoneId)
            .SingleOrDefaultAsync(cancellationToken);
        return DataLockRules.TodayIn(clock, timeZoneId);
    }
}
