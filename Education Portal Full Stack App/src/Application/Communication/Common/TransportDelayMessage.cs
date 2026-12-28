using EducationPortal.Application.Common.Localization;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// The text of a route delay notice in one language (en, ar or ur), read from <c>NotificationMessages</c>. It names the route and the
/// minutes, never a student.
/// </summary>
public static class TransportDelayMessage
{
    public static (string Subject, string Body) Render(string? languageCode, string routeName, int delayMinutes)
    {
        var culture = MessageCulture.For(languageCode);
        var subject = NotificationMessages.ResourceManager.GetString("TransportDelaySubject", culture)
            ?? throw new InvalidOperationException("The transport delay subject is missing.");
        var body = NotificationMessages.ResourceManager.GetString("TransportDelayBody", culture)
            ?? throw new InvalidOperationException("The transport delay body is missing.");

        return (subject, string.Format(culture, body, routeName, delayMinutes));
    }
}
