using System.Globalization;
using System.Text.RegularExpressions;

namespace EducationPortal.Domain.ValueObjects;

/// <summary>
/// The human reference of an admission enquiry, <c>ENQ-YYYY-NNNN</c>: the year it was submitted and a sequence number that
/// counts the school's enquiries (EDP-28). The sequence is per school, not per year, so it only grows; the year is the year
/// of submission. Unique per school (the database index is on SchoolId and Code).
/// </summary>
public static partial class EnquiryCode
{
    public const string Prefix = "ENQ";
    public const int SequenceDigits = 4;
    public const int MaxSequence = 9999;

    /// <summary>The length of every code: <c>ENQ-2026-0001</c>.</summary>
    public const int Length = 13;

    [GeneratedRegex(@"^ENQ-\d{4}-\d{4}$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    /// <summary>Formats a code from a year and a sequence number of 1 to 9999.</summary>
    public static string Format(int year, int sequence)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(year, 2000);
        ArgumentOutOfRangeException.ThrowIfLessThan(sequence, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sequence, MaxSequence);

        return string.Create(CultureInfo.InvariantCulture, $"{Prefix}-{year:0000}-{sequence:0000}");
    }

    /// <summary>True when the text has the <c>ENQ-YYYY-NNNN</c> shape.</summary>
    public static bool IsValid(string? code) => code is not null && Pattern().IsMatch(code);

    /// <summary>The sequence number of a code. Throws when the code is not in the <c>ENQ-YYYY-NNNN</c> shape.</summary>
    public static int SequenceOf(string code)
    {
        if (!IsValid(code))
        {
            throw new ArgumentException("An enquiry code has the form ENQ-YYYY-NNNN.", nameof(code));
        }

        return int.Parse(code.AsSpan(^SequenceDigits..), NumberStyles.None, CultureInfo.InvariantCulture);
    }
}
