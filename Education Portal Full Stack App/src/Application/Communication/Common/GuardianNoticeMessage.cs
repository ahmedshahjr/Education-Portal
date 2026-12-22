using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// The text of the notices sent to guardians (fee invoice, payment receipt, exam results, absence) in one language (en, ar or ur),
/// read from <c>NotificationMessages</c>. No notice names a student or shows a score or an amount: the guardian opens the portal
/// to see the details. An unknown language falls back to English.
/// </summary>
public static class GuardianNoticeMessage
{
    /// <summary>The school's language: its country's default, or English when it has no country.</summary>
    public static async Task<string?> SchoolLanguageAsync(IApplicationDbContext context, int schoolId, CancellationToken cancellationToken)
    {
        var countryId = await context.Schools.AsNoTracking()
            .Where(s => s.Id == schoolId)
            .Select(s => s.CountryId)
            .SingleOrDefaultAsync(cancellationToken);
        if (countryId is null)
        {
            return null;
        }

        return await context.Countries.AsNoTracking()
            .Where(c => c.Id == countryId.Value)
            .Select(c => c.DefaultLanguage)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public static (string Subject, string Body) FeeInvoice(string? languageCode, string number, DateOnly dueDate)
    {
        var culture = MessageCulture.For(languageCode);
        return (
            Get("FeeInvoiceSubject", culture),
            string.Format(culture, Get("FeeInvoiceBody", culture), number, dueDate.ToString("d", culture)));
    }

    public static (string Subject, string Body) FeeReceipt(string? languageCode, string number)
    {
        var culture = MessageCulture.For(languageCode);
        return (Get("FeeReceiptSubject", culture), string.Format(culture, Get("FeeReceiptBody", culture), number));
    }

    public static (string Subject, string Body) ExamResults(string? languageCode)
    {
        var culture = MessageCulture.For(languageCode);
        return (Get("ExamResultsSubject", culture), Get("ExamResultsBody", culture));
    }

    public static (string Subject, string Body) AbsenceAlert(string? languageCode, DateOnly date)
    {
        var culture = MessageCulture.For(languageCode);
        return (
            Get("AbsenceAlertSubject", culture),
            string.Format(culture, Get("AbsenceAlertBody", culture), date.ToString("d", culture)));
    }

    private static string Get(string name, System.Globalization.CultureInfo culture) =>
        NotificationMessages.ResourceManager.GetString(name, culture)
        ?? throw new InvalidOperationException($"The notification text {name} is missing.");
}
