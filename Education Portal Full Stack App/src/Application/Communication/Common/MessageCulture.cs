using System.Globalization;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// The culture a school's messages are written in (en, ar or ur). An unknown or missing language falls back to English.
/// </summary>
public static class MessageCulture
{
    public const string FallbackLanguage = "en";

    public static CultureInfo For(string? languageCode)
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
