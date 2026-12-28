namespace EducationPortal.Application.StaffProfiles;

/// <summary>
/// The IBAN rules (ISO 13616): a two-letter country code, two check digits and up to 30 letters and digits, checked
/// with the mod-97 test. Spaces are removed and letters are upper-cased before the check, so the same account always
/// gives the same value.
/// </summary>
public static class IbanRules
{
    public static string Normalize(string iban) =>
        new(iban.Where(c => !char.IsWhiteSpace(c)).Select(char.ToUpperInvariant).ToArray());

    public static bool IsValid(string iban)
    {
        var value = Normalize(iban);
        if (value.Length is < 15 or > 34)
        {
            return false;
        }

        if (!char.IsAsciiLetterUpper(value[0]) || !char.IsAsciiLetterUpper(value[1])
            || !char.IsAsciiDigit(value[2]) || !char.IsAsciiDigit(value[3]))
        {
            return false;
        }

        if (!value.Skip(4).All(c => char.IsAsciiLetterOrDigit(c)))
        {
            return false;
        }

        // Move the first four characters to the end, turn letters into 10 to 35, and test the number modulo 97.
        var rearranged = value[4..] + value[..4];
        var remainder = 0;
        foreach (var c in rearranged)
        {
            var digits = char.IsAsciiDigit(c) ? c.ToString() : (c - 'A' + 10).ToString();
            foreach (var d in digits)
            {
                remainder = (remainder * 10 + (d - '0')) % 97;
            }
        }

        return remainder == 1;
    }
}
