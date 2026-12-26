using EducationPortal.Application.Common.Localization;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// The text of the in-app alerts about substitute cover (EDP-60), in one language (en, ar or ur), read from
/// <c>NotificationMessages</c>: the alert to a substitute when a lesson is assigned to them, and the alert to the approver of a
/// leave when its lessons have no substitute yet. Dates and times are shown in the language's culture.
/// </summary>
public static class SubstituteMessages
{
    public static (string Subject, string Body) SubstituteAssigned(string? languageCode, string courseName, DateOnly date, TimeOnly start, TimeOnly end)
    {
        var culture = MessageCulture.For(languageCode);
        var day = date.ToDateTime(TimeOnly.MinValue).ToString("d", culture);
        var subject = Get("SubstituteAssignedSubject", culture);
        var body = Get("SubstituteAssignedBody", culture);
        return (
            string.Format(culture, subject, day),
            string.Format(culture, body, courseName, day, start.ToString("t", culture), end.ToString("t", culture)));
    }

    public static (string Subject, string Body) UncoveredPeriods(string? languageCode, string teacherName, DateOnly from, DateOnly to, int lessons)
    {
        var culture = MessageCulture.For(languageCode);
        var subject = Get("UncoveredPeriodsSubject", culture);
        var body = Get("UncoveredPeriodsBody", culture);
        var start = from.ToDateTime(TimeOnly.MinValue).ToString("d", culture);
        var end = to.ToDateTime(TimeOnly.MinValue).ToString("d", culture);
        return (string.Format(culture, subject, teacherName), string.Format(culture, body, teacherName, start, end, lessons.ToString(culture)));
    }

    private static string Get(string name, System.Globalization.CultureInfo culture) =>
        NotificationMessages.ResourceManager.GetString(name, culture)
        ?? throw new InvalidOperationException($"The notification text {name} is missing.");
}
