using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.Leave;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>
/// The leave rules shared by the HR office (ApplyLeave) and by staff applying for their own leave (EDP-18, Self-Service):
/// no overlap with a leave that is not rejected, and the billable days with the weekend sandwich rule.
/// </summary>
public static class LeaveRequestRules
{
    public static async Task EnsureNoOverlapAsync(IApplicationDbContext context, int staffId, DateOnly start, DateOnly end, CancellationToken cancellationToken)
    {
        var overlaps = await context.LeaveApplications.AnyAsync(
            l => l.UserDetailsId == staffId
                && l.Status != LeaveStatus.Rejected
                && l.StartDate <= end
                && l.EndDate >= start,
            cancellationToken);
        if (overlaps)
        {
            throw CalendarRules.Invalid("StartDate", ValidationMessages.LeaveOverlaps);
        }
    }

    public static async Task<int> CountBillableDaysAsync(IApplicationDbContext context, int schoolId, int campusId, DateOnly start, DateOnly end, CancellationToken cancellationToken)
    {
        var weekendDays = await CountryWeekendDaysAsync(context, schoolId, cancellationToken);
        var holidays = await HolidayDaysAsync(context, campusId, start, end, cancellationToken);
        var billableDays = LeaveDayCounter.Count(start, end, weekendDays, holidays);
        if (billableDays == 0)
        {
            throw CalendarRules.Invalid("StartDate", ValidationMessages.LeaveNoWorkingDay);
        }

        return billableDays;
    }

    private static async Task<IReadOnlyCollection<DayOfWeek>> CountryWeekendDaysAsync(IApplicationDbContext context, int schoolId, CancellationToken cancellationToken)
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

    private static async Task<HashSet<DateOnly>> HolidayDaysAsync(IApplicationDbContext context, int campusId, DateOnly start, DateOnly end, CancellationToken cancellationToken)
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
