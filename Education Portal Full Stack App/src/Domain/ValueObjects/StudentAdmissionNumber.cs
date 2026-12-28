using System.Globalization;
using System.Text.RegularExpressions;

namespace EducationPortal.Domain.ValueObjects;

/// <summary>
/// The admission number of a student, <c>ADM-CCCC-YYYY-NNNN</c>: the campus code, the year of admission and a sequence that
/// counts the campus's admissions in that year (EDP-29). The sequence only grows within a campus and year. Unique per school
/// (the database index is on SchoolId and AdmissionNumber).
/// </summary>
public static partial class StudentAdmissionNumber
{
    public const string Prefix = "ADM";
    public const int CampusCodeLength = 4;
    public const int SequenceDigits = 4;
    public const int MaxSequence = 9999;

    /// <summary>The length of every number: <c>ADM-0001-2026-0001</c>.</summary>
    public const int Length = 18;

    [GeneratedRegex(@"^ADM-\d{4}-\d{4}-\d{4}$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    [GeneratedRegex(@"^\d{4}$", RegexOptions.CultureInvariant)]
    private static partial Regex CampusCodePattern();

    /// <summary>The start of every number of one campus and year, for finding the latest one: <c>ADM-0001-2026-</c>.</summary>
    public static string PrefixFor(string campusCode, int year)
    {
        ArgumentException.ThrowIfNullOrEmpty(campusCode);
        if (!CampusCodePattern().IsMatch(campusCode))
        {
            throw new ArgumentException("A campus code has four digits.", nameof(campusCode));
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(year, 2000);
        return string.Create(CultureInfo.InvariantCulture, $"{Prefix}-{campusCode}-{year:0000}-");
    }

    /// <summary>Formats a number from a campus code, a year and a sequence number of 1 to 9999.</summary>
    public static string Format(string campusCode, int year, int sequence)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sequence, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sequence, MaxSequence);
        return string.Create(CultureInfo.InvariantCulture, $"{PrefixFor(campusCode, year)}{sequence:0000}");
    }

    /// <summary>True when the text has the <c>ADM-CCCC-YYYY-NNNN</c> shape.</summary>
    public static bool IsValid(string? number) => number is not null && Pattern().IsMatch(number);

    /// <summary>The sequence number of a number. Throws when the number is not in the <c>ADM-CCCC-YYYY-NNNN</c> shape.</summary>
    public static int SequenceOf(string number)
    {
        if (!IsValid(number))
        {
            throw new ArgumentException("A student admission number has the form ADM-CCCC-YYYY-NNNN.", nameof(number));
        }

        return int.Parse(number.AsSpan(^SequenceDigits..), NumberStyles.None, CultureInfo.InvariantCulture);
    }
}
