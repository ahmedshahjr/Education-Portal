using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>The non-working days that leave counts around: the country's weekend and the campus's holidays (EDP-57).</summary>
public static class LeaveCalendar
{
    /// <summary>The country's weekend days of the school; a school with no country has none (EDP-57).</summary>
    public static async Task<IReadOnlyCollection<DayOfWeek>> WeekendDaysAsync(IApplicationDbContext context, int schoolId, CancellationToken cancellationToken)
    {
        // A school without a country has no weekend in the rules, so every calendar day counts as a working day.
        var countryId = await context.Schools.Where(s => s.Id == schoolId).Select(s => s.CountryId).FirstOrDefaultAsync(cancellationToken);
        if (countryId is null)
        {
            return [];
        }

        var country = await context.Countries.AsNoTracking().FirstOrDefaultAsync(c => c.Id == countryId, cancellationToken);
        return country?.WeekendDays ?? [];
    }

    /// <summary>The school holidays of a campus inside the dates, not counting tentative ones (EDP-57).</summary>
    public static async Task<HashSet<DateOnly>> HolidayDaysAsync(IApplicationDbContext context, int campusId, DateOnly start, DateOnly end, CancellationToken cancellationToken)
    {
        // A tentative holiday may still move, so it does not reduce the leave days.
        var ranges = await context.Holidays
            .AsNoTracking()
            .Where(h => h.CampusId == campusId && !h.IsTentative && h.StartDate <= end && h.EndDate >= start)
            .Select(h => new { h.StartDate, h.EndDate })
            .ToListAsync(cancellationToken);

        var days = new HashSet<DateOnly>();
        foreach (var range in ranges)
        {
            for (var day = range.StartDate; day <= range.EndDate; day = day.AddDays(1))
            {
                days.Add(day);
            }
        }

        return days;
    }
}
