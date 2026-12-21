namespace EducationPortal.Domain.Leave;

/// <summary>
/// Counts the billable leave days of a leave application (EDP-57). A day is a working day unless it is one of the
/// country's weekend days or a school holiday. The weekend sandwich rule: non-working days that fall between the first
/// and the last working day of the leave count as leave too, because the person cannot work them either. Leading and
/// trailing non-working days do not count.
/// </summary>
public static class LeaveDayCounter
{
    public static int Count(DateOnly start, DateOnly end, IReadOnlyCollection<DayOfWeek> weekendDays, IReadOnlySet<DateOnly> holidays)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(start, end, nameof(end));

        DateOnly? firstWorking = null;
        DateOnly? lastWorking = null;
        for (var day = start; day <= end; day = day.AddDays(1))
        {
            if (IsWorkingDay(day, weekendDays, holidays))
            {
                firstWorking ??= day;
                lastWorking = day;
            }
        }

        if (firstWorking is null || lastWorking is null)
        {
            return 0;
        }

        var working = 0;
        var sandwiched = 0;
        for (var day = firstWorking.Value; day <= lastWorking.Value; day = day.AddDays(1))
        {
            if (IsWorkingDay(day, weekendDays, holidays))
            {
                working++;
            }
            else
            {
                sandwiched++;
            }
        }

        return working + sandwiched;
    }

    private static bool IsWorkingDay(DateOnly day, IReadOnlyCollection<DayOfWeek> weekendDays, IReadOnlySet<DateOnly> holidays)
        => !weekendDays.Contains(day.DayOfWeek) && !holidays.Contains(day);
}
