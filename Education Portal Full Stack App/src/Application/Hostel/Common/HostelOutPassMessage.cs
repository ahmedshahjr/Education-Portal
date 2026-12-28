using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Communication.Common;

namespace EducationPortal.Application.Hostel.Common;

/// <summary>
/// The in-app notice a guardian receives when an out-pass for their child is authorized (EDP-89), in the school's language, read from
/// <c>NotificationMessages</c>. It names no student, only that a pass was authorized. An unknown language falls back to English.
/// </summary>
public static class HostelOutPassMessage
{
    public static (string Subject, string Body) Render(string? languageCode)
    {
        var culture = MessageCulture.For(languageCode);
        var subject = NotificationMessages.ResourceManager.GetString("OutPassAuthorizedSubject", culture)
            ?? throw new InvalidOperationException("The out-pass notice subject is missing.");
        var body = NotificationMessages.ResourceManager.GetString("OutPassAuthorizedBody", culture)
            ?? throw new InvalidOperationException("The out-pass notice body is missing.");
        return (subject, body);
    }
}
