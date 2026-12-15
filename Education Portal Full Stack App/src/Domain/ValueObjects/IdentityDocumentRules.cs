using System.Text.RegularExpressions;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.ValueObjects;

/// <summary>
/// Which identity documents each country pack asks for (EDP-27). The pack code is the country code, and
/// <c>GLOBAL_DEFAULT</c> asks for none. The number formats are added with the storage of the numbers, after EDP-4.
/// </summary>
public static class IdentityDocumentRules
{
    /// <summary>
    /// The longest number any document is accepted with. The formats are checked one by one; the UAE formats are not
    /// confirmed yet, so this is only a bound on the input.
    /// </summary>
    public const int NumberMaxLength = 32;

    private static readonly Regex CnicPattern = new(@"^[0-9]{5}-[0-9]{7}-[0-9]$", RegexOptions.CultureInvariant);
    private static readonly Regex SaudiNationalIdPattern = new(@"^1[0-9]{9}$", RegexOptions.CultureInvariant);
    private static readonly Regex SaudiIqamaPattern = new(@"^2[0-9]{9}$", RegexOptions.CultureInvariant);

    /// <summary>
    /// Whether the number format of the document is confirmed. The Emirates ID and the UAE Iqama are not yet (TODO), so
    /// no number for them is accepted until the format is given.
    /// </summary>
    public static bool IsFormatConfirmed(IdentityDocumentType document) => document is not (IdentityDocumentType.EmiratesId or IdentityDocumentType.UaeIqama);

    /// <summary>Whether the number has the format of the document. Only for a document whose format is confirmed.</summary>
    public static bool IsValidNumber(IdentityDocumentType document, string number) => document switch
    {
        IdentityDocumentType.Cnic => CnicPattern.IsMatch(number),
        IdentityDocumentType.SaudiNationalId => SaudiNationalIdPattern.IsMatch(number),
        IdentityDocumentType.SaudiIqama => SaudiIqamaPattern.IsMatch(number),
        _ => false,
    };

    public static IReadOnlyList<IdentityDocumentType> ForCountryPack(string? packCode) => packCode switch
    {
        "PK" => [IdentityDocumentType.Cnic],
        "SA" => [IdentityDocumentType.SaudiNationalId, IdentityDocumentType.SaudiIqama],
        "AE" => [IdentityDocumentType.EmiratesId, IdentityDocumentType.UaeIqama],
        _ => [],
    };
}
