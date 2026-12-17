using System.Text.RegularExpressions;
using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A family of a school (the table <c>Households</c>): the siblings and the guardians who share one set of records (EDP-31).
/// Owned by the school (<see cref="SchoolId"/>) and covered by the tenant query filter (SEC-AUTHZ-03). A household has a
/// code that is unique within its school. Students are linked to it through <see cref="StudentProfile.HouseholdId"/>; a
/// student belongs to at most one household.
/// </summary>
public class Household : BaseAuditableEntity, ITenantOwned
{
    public const int CodeMaxLength = 20;

    private static readonly Regex CodePattern = new("^[A-Z0-9][A-Z0-9-]{1,18}[A-Z0-9]$", RegexOptions.CultureInvariant);

    private Household()
    {
        // For EF Core.
        Code = string.Empty;
    }

    private Household(int schoolId, string code)
    {
        SchoolId = schoolId;
        Code = code;
    }

    /// <summary>Creates a household. The code is trimmed and upper-cased; it is 3 to 20 letters, digits or hyphens.</summary>
    public static Household Create(int schoolId, string code)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        var normalised = code.Trim().ToUpperInvariant();
        if (normalised.Length > CodeMaxLength || !CodePattern.IsMatch(normalised))
        {
            throw new ArgumentException("A household code is 3 to 20 letters, digits or hyphens, and starts and ends with a letter or digit.", nameof(code));
        }

        return new Household(schoolId, normalised);
    }

    public int SchoolId { get; private set; }

    /// <summary>The household code, unique within the school, for example <c>HH-0042</c>.</summary>
    public string Code { get; private set; }
}
