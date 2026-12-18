using System.Globalization;
using EducationPortal.Application.Common.Localization;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// The text of a subscription renewal reminder in one language (en, ar or ur), read from <c>NotificationMessages</c>. The date
/// is shown in that language's culture. An unknown language falls back to English.
/// </summary>
public static class RenewalReminderMessage
{
    public const string FallbackLanguage = "en";

    public static (string Subject, string Body) Render(string? languageCode, DateOnly periodEnd)
    {
        var culture = CultureFor(languageCode);
        var subject = NotificationMessages.ResourceManager.GetString("RenewalReminderSubject", culture)
            ?? throw new InvalidOperationException("The renewal reminder subject is missing.");
        var body = NotificationMessages.ResourceManager.GetString("RenewalReminderBody", culture)
            ?? throw new InvalidOperationException("The renewal reminder body is missing.");

        return (subject, string.Format(culture, body, periodEnd.ToString("d", culture)));
    }

    private static CultureInfo CultureFor(string? languageCode)
    {
        var code = languageCode is { Length: > 0 } ? languageCode : FallbackLanguage;
        return code switch
        {
            "ar" => CultureInfo.GetCultureInfo("ar"),
            "ur" => CultureInfo.GetCultureInfo("ur"),
            _ => CultureInfo.GetCultureInfo(FallbackLanguage),
        };
    }
}
