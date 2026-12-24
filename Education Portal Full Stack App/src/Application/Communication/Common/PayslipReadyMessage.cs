using EducationPortal.Application.Common.Localization;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// The text of the payslip-ready notice in one language (en, ar or ur), read from <c>NotificationMessages</c>. It names no amount:
/// the staff member opens the payroll section of the portal to see the payslip.
/// </summary>
public static class PayslipReadyMessage
{
    public static (string Subject, string Body) Render(string? languageCode, DateOnly billingMonth)
    {
        var culture = MessageCulture.For(languageCode);
        var subject = NotificationMessages.ResourceManager.GetString("PayslipReadySubject", culture)
            ?? throw new InvalidOperationException("The payslip ready subject is missing.");
        var body = NotificationMessages.ResourceManager.GetString("PayslipReadyBody", culture)
            ?? throw new InvalidOperationException("The payslip ready body is missing.");

        return (subject, string.Format(culture, body, billingMonth.ToString("MMMM yyyy", culture)));
    }
}
