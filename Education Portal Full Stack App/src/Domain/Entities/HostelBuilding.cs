using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A hostel building of a campus (Hostel module, table <c>hostel.HostelBuildings</c>). Campus-scoped: a building belongs to one
/// campus, and its names are unique per campus. The gender policy is stored as a value only. Nothing matches it against students
/// yet: that needs the Pre-Dev Privacy Review for minor data (gender, roll call, guardian collection).
/// </summary>
public class HostelBuilding : BaseAuditableEntity, ITenantOwned
{
    public const int NameMaxLength = 100;

    private HostelBuilding()
    {
        // For EF Core.
    }

    private HostelBuilding(int schoolId, int campusId, string name, SchoolGenderPolicy genderPolicy, decimal? monthlyMessRate)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        Name = name;
        GenderPolicy = genderPolicy;
        MonthlyMessRate = monthlyMessRate;
    }

    /// <summary>Creates a building. The monthly mess rate is what each boarder pays per month for meals; null means meals are not billed.</summary>
    public static HostelBuilding Create(int schoolId, int campusId, string name, SchoolGenderPolicy genderPolicy, decimal? monthlyMessRate = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A hostel building needs a name.", nameof(name));
        }

        var trimmedName = name.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedName.Length, NameMaxLength, nameof(name));
        if (!Enum.IsDefined(genderPolicy))
        {
            throw new ArgumentOutOfRangeException(nameof(genderPolicy), "Unknown gender policy.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(monthlyMessRate ?? 0m, nameof(monthlyMessRate));

        return new HostelBuilding(schoolId, campusId, trimmedName, genderPolicy, monthlyMessRate);
    }

    /// <summary>Renames the building and sets its gender policy. The name stays unique per campus (checked by the caller).</summary>
    public void Update(string name, SchoolGenderPolicy genderPolicy, decimal? monthlyMessRate = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A hostel building needs a name.", nameof(name));
        }

        var trimmedName = name.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedName.Length, NameMaxLength, nameof(name));
        if (!Enum.IsDefined(genderPolicy))
        {
            throw new ArgumentOutOfRangeException(nameof(genderPolicy), "Unknown gender policy.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(monthlyMessRate ?? 0m, nameof(monthlyMessRate));

        Name = trimmedName;
        GenderPolicy = genderPolicy;
        MonthlyMessRate = monthlyMessRate;
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public SchoolGenderPolicy GenderPolicy { get; private set; }

    /// <summary>What each boarder of the building pays per month for meals (Mess, billed through Fees). Null when meals are not billed.</summary>
    public decimal? MonthlyMessRate { get; private set; }
}
