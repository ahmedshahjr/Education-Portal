using EducationPortal.Application.Common.Localization;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// The text of the alert a student gets when homework is published (EDP-61), in one language (en, ar or ur), read from
/// <c>NotificationMessages</c>. The title is cut to the subject's length; the due date is shown in the language's culture.
/// </summary>
public static class HomeworkPublishedMessage
{
    /// <summary>The most characters of the homework title that fit the subject line.</summary>
    public const int TitleMaxLength = 150;

    public static (string Subject, string Body) Render(string? languageCode, string title, DateTimeOffset dueAt)
    {
        var culture = MessageCulture.For(languageCode);
        var subject = NotificationMessages.ResourceManager.GetString("HomeworkPublishedSubject", culture)
            ?? throw new InvalidOperationException("The homework alert subject is missing.");
        var body = NotificationMessages.ResourceManager.GetString("HomeworkPublishedBody", culture)
            ?? throw new InvalidOperationException("The homework alert body is missing.");

        var shortTitle = title.Length > TitleMaxLength ? title[..TitleMaxLength] : title;
        return (string.Format(culture, subject, shortTitle), string.Format(culture, body, shortTitle, dueAt.UtcDateTime.ToString("d", culture)));
    }
}
