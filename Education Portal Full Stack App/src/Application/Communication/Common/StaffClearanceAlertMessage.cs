using EducationPortal.Application.Common.Localization;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// The text of a staff clearance expiry alert in one language (en, ar or ur), read from <c>NotificationMessages</c>. It names no
/// person: the administrator opens the clearance list to see who it is about. The date is shown in the language's culture.
/// </summary>
public static class StaffClearanceAlertMessage
{
    public static (string Subject, string Body) Render(string? languageCode, DateOnly expiryDate)
    {
        var culture = MessageCulture.For(languageCode);
        var subject = NotificationMessages.ResourceManager.GetString("StaffClearanceAlertSubject", culture)
            ?? throw new InvalidOperationException("The staff clearance alert subject is missing.");
        var body = NotificationMessages.ResourceManager.GetString("StaffClearanceAlertBody", culture)
            ?? throw new InvalidOperationException("The staff clearance alert body is missing.");

        return (subject, string.Format(culture, body, expiryDate.ToString("d", culture)));
    }
}
