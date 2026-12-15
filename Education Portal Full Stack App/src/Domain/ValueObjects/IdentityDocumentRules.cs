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

    // 15 digits: 784, the year, a 7-digit sequence and a check digit, with optional hyphens. Source: Microsoft Purview's UAE
    // identity card definition and the Emirates ID format guide (see the PR). The Luhn check is not applied yet.
    private static readonly Regex EmiratesIdPattern = new(@"^784-?[0-9]{4}-?[0-9]{7}-?[0-9]$", RegexOptions.CultureInvariant);

    /// <summary>
    /// Whether the number format of the document is confirmed. The UAE Iqama is not (TODO: no published format was found),
    /// so no number for it is accepted until the format is given.
    /// </summary>
    public static bool IsFormatConfirmed(IdentityDocumentType document) => document is not IdentityDocumentType.UaeIqama;

    /// <summary>Whether the number has the format of the document. Only for a document whose format is confirmed.</summary>
    public static bool IsValidNumber(IdentityDocumentType document, string number) => document switch
    {
        IdentityDocumentType.Cnic => CnicPattern.IsMatch(number),
        IdentityDocumentType.SaudiNationalId => SaudiNationalIdPattern.IsMatch(number),
        IdentityDocumentType.SaudiIqama => SaudiIqamaPattern.IsMatch(number),
        IdentityDocumentType.EmiratesId => EmiratesIdPattern.IsMatch(number),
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
