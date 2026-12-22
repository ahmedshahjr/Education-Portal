using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A club of a campus that students can join (EDP-64, table <c>academics.Clubs</c>). Campus-scoped: a club belongs to one campus,
/// and its members are read only on campuses the user may see in the Clubs module.
/// </summary>
public class Club : BaseAuditableEntity, ITenantOwned
{
    public const int NameMaxLength = 200;
    public const int DescriptionMaxLength = 2000;

    private Club()
    {
        // For EF Core.
    }

    private Club(int schoolId, int campusId, string name, string? description)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        Name = name;
        Description = description;
    }

    public static Club Create(int schoolId, int campusId, string name, string? description)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A club needs a name.", nameof(name));
        }

        var trimmedName = name.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedName.Length, NameMaxLength, nameof(name));

        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (trimmedDescription is not null)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmedDescription.Length, DescriptionMaxLength, nameof(description));
        }

        return new Club(schoolId, campusId, trimmedName, trimmedDescription);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }
}
