using System.Text.RegularExpressions;

namespace EducationPortal.Domain.ValueObjects;

/// <summary>
/// The format rules for contact details of a campus and of a person. Shared by the entities and the validators, so the
/// same rule applies wherever a value is entered (SEC-INPUT-01).
/// </summary>
public static partial class ContactRules
{
    public const int PhoneMaxLength = 30;
    public const int PhoneMinDigits = 7;
    public const int PhoneMaxDigits = 15;
    public const int PostalCodeMaxLength = 10;
    public const int WebsiteMaxLength = 2048;
    public const int EmailMaxLength = 254;

    /// <summary>An optional leading +, then digits, spaces, hyphens and brackets. Between 7 and 15 digits (E.164).</summary>
    public static bool IsValidPhone(string value) =>
        value.Length <= PhoneMaxLength
        && PhonePattern().IsMatch(value)
        && value.Count(char.IsAsciiDigit) is >= PhoneMinDigits and <= PhoneMaxDigits;

    /// <summary>
    /// Normalises a phone number to E.164 (<c>+</c> then the digits, no spaces or brackets, a non-zero first digit, 7 to 15
    /// digits), or returns null when the value is not an international number. Only numbers written with a leading <c>+</c>
    /// have a normalised form, so a national number without a country code is never matched for sign-in.
    /// </summary>
    public static string? NormalizeE164(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > PhoneMaxLength)
        {
            return null;
        }

        var trimmed = value.Trim();
        if (!trimmed.StartsWith('+') || !PhonePattern().IsMatch(trimmed))
        {
            return null;
        }

        var digits = new string(trimmed.Where(char.IsAsciiDigit).ToArray());
        if (digits.Length is < PhoneMinDigits or > PhoneMaxDigits || digits[0] == '0')
        {
            return null;
        }

        return "+" + digits;
    }

    /// <summary>
    /// The key two guardian phone numbers are compared by when they look for siblings (EDP-31). Every format of the same
    /// number gives the same key: <c>+92 300-1234567</c>, <c>0092300 1234567</c> and the national <c>0300 1234567</c> (with the
    /// school's country calling code, for example <c>92</c>) all become <c>+923001234567</c>. Without a calling code a
    /// national number keeps its digits only, so it matches only a number written the same way.
    /// </summary>
    public static string MatchKey(string phone, string? countryCallingCode)
    {
        var trimmed = phone.Trim();
        var digits = new string(trimmed.Where(char.IsAsciiDigit).ToArray());
        if (trimmed.StartsWith('+'))
        {
            return "+" + digits;
        }

        if (trimmed.StartsWith("00", StringComparison.Ordinal))
        {
            return "+" + digits[2..];
        }

        var callingCode = new string((countryCallingCode ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        if (callingCode.Length > 0 && digits.StartsWith('0'))
        {
            return "+" + callingCode + digits[1..];
        }

        return digits;
    }

    /// <summary>Letters, digits, spaces and hyphens, up to 10 characters, starting with a letter or digit.</summary>
    public static bool IsValidPostalCode(string value) =>
        value.Length <= PostalCodeMaxLength && PostalCodePattern().IsMatch(value);

    /// <summary>A single address such as <c>name@example.com</c>, up to 254 characters, with no display name.</summary>
    public static bool IsValidEmail(string value) =>
        value.Length <= EmailMaxLength
        && System.Net.Mail.MailAddress.TryCreate(value, out var address)
        && address.Address == value;

    /// <summary>An absolute http or https address, up to 2048 characters.</summary>
    public static bool IsValidWebsite(string value) =>
        value.Length <= WebsiteMaxLength
        && Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri.Scheme is "http" or "https";

    [GeneratedRegex(@"^\+?[0-9][0-9 ()\-]*$")]
    private static partial Regex PhonePattern();

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9 \-]*$")]
    private static partial Regex PostalCodePattern();
}
