using EducationPortal.Application.Common.Localization;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// The text of a provisional admission deadline reminder in one language (en, ar or ur), read from <c>NotificationMessages</c>.
/// It names the child, because the administrator needs to know whose document is missing. The date is shown in the language's
/// culture. An unknown language falls back to English.
/// </summary>
public static class ProvisionalDeadlineMessage
{
    public static (string Subject, string Body) Render(string? languageCode, string studentName, DateOnly deadline)
    {
        var culture = MessageCulture.For(languageCode);
        var subject = NotificationMessages.ResourceManager.GetString("ProvisionalDeadlineSubject", culture)
            ?? throw new InvalidOperationException("The provisional deadline subject is missing.");
        var body = NotificationMessages.ResourceManager.GetString("ProvisionalDeadlineBody", culture)
            ?? throw new InvalidOperationException("The provisional deadline body is missing.");

        return (subject, string.Format(culture, body, studentName, deadline.ToString("d", culture)));
    }
}
