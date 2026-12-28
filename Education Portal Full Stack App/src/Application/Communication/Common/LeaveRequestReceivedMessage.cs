using EducationPortal.Application.Common.Localization;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// The text of the leave-request notice in one language (en, ar or ur), read from <c>NotificationMessages</c> (EDP-65). It names
/// neither the child nor the parent nor the reason: the staff member opens Leave requests to read the request.
/// </summary>
public static class LeaveRequestReceivedMessage
{
    public static (string Subject, string Body) Render(string? languageCode)
    {
        var culture = MessageCulture.For(languageCode);
        var subject = NotificationMessages.ResourceManager.GetString("LeaveRequestReceivedSubject", culture)
            ?? throw new InvalidOperationException("The leave request subject is missing.");
        var body = NotificationMessages.ResourceManager.GetString("LeaveRequestReceivedBody", culture)
            ?? throw new InvalidOperationException("The leave request body is missing.");

        return (subject, body);
    }
}
