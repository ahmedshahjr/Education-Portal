namespace EducationPortal.Application.Households.Common;

/// <summary>The comparable form of a phone number, so "+1 555-555-0100" and "+15555550100" are the same family.</summary>
public static class PhoneKey
{
    /// <summary>Keeps the digits and a leading plus.</summary>
    public static string Of(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        return phone.TrimStart().StartsWith('+') ? "+" + digits : digits;
    }
}
