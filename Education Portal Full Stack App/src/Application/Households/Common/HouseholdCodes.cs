namespace EducationPortal.Application.Households.Common;

/// <summary>Codes for households the system creates itself. A code typed by staff is validated on its own.</summary>
public static class HouseholdCodes
{
    /// <summary>The prefix and twelve random hex digits, unique in practice.</summary>
    public static string New(string prefix) => prefix + "-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
}
