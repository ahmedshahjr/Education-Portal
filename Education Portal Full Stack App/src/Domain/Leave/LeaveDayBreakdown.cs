namespace EducationPortal.Domain.Leave;

/// <summary>
/// How the calendar days of a leave split (EDP-57): the weekend days, the holidays that are not on a weekend, the days the
/// weekend sandwich rule adds, and the billable total. The total is the same as <see cref="LeaveDayCounter"/> gives.
/// </summary>
public readonly record struct LeaveDayBreakdown(int CalendarDays, int WeekendDays, int HolidayDays, int SandwichedDays, int BillableDays)
{
    public static LeaveDayBreakdown Of(DateOnly start, DateOnly end, IReadOnlyCollection<DayOfWeek> weekendDays, IReadOnlySet<DateOnly> holidays)
    {
        var calendar = 0;
        var weekend = 0;
        var holiday = 0;
        for (var day = start; day <= end; day = day.AddDays(1))
        {
            calendar++;
            if (weekendDays.Contains(day.DayOfWeek))
            {
                weekend++;
            }
            else if (holidays.Contains(day))
            {
                holiday++;
            }
        }

        var billable = LeaveDayCounter.Count(start, end, weekendDays, holidays);
        return new LeaveDayBreakdown(calendar, weekend, holiday, billable - (calendar - weekend - holiday), billable);
    }
}
