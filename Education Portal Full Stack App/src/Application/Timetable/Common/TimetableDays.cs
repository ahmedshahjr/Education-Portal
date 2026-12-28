using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Timetable.Common;

/// <summary>The weekday of a calendar date, Monday first, as the timetable stores it.</summary>
public static class TimetableDays
{
    public static Weekday ForDate(DateOnly date) => (Weekday)((((int)date.DayOfWeek) + 6) % 7 + 1);
}
