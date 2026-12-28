using EducationPortal.Application.Common.Localization;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// Adds the school's localized footer to a broadcast body, so the recipient sees in their school's language that the message
/// came from the school. The composer writes the title and body; only this footer is localized by the system. The composer's
/// body is limited by <see cref="FooterReserve"/> so the footer always fits the outbox body limit.
/// </summary>
public static class BroadcastMessage
{
    public const int FooterReserve = 200;

    public static string RenderBody(string? languageCode, string? body)
    {
        var culture = MessageCulture.For(languageCode);
        var footer = NotificationMessages.ResourceManager.GetString("BroadcastFooter", culture)
            ?? throw new InvalidOperationException("The broadcast footer is missing.");

        return string.IsNullOrWhiteSpace(body) ? footer : $"{body}\n\n{footer}";
    }
}
