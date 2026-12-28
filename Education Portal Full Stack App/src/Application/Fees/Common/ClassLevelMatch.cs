using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Fees.Common;

/// <summary>
/// Matches a student's class as typed at admission (<c>Class 1</c>, <c>class-1</c>) with a fee grade (<see cref="ClassLevel"/>).
/// Letters and digits are compared, ignoring case and spaces, so <c>Class 1</c> and <c>Class1</c> are the same grade.
/// </summary>
public static class ClassLevelMatch
{
    public static bool Matches(string classApplied, ClassLevel level) => Normalise(classApplied) == Normalise(level.ToString());

    private static string Normalise(string text) =>
        new string(text.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
}
