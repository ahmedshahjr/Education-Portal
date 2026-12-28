using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A section of a class offering on one campus, such as "Grade 5 - A" (the table <c>Sections</c>). Teachers are assigned to
/// it through <see cref="TeacherSectionAssignment"/>. Owned by the school and covered by the tenant query filter (SEC-AUTHZ-03).
/// </summary>
public class Section : BaseAuditableEntity, ITenantOwned
{
    public const int NameMaxLength = 50;

    private Section()
    {
        // For EF Core.
    }

    private Section(int schoolId, int campusId, int classOfferingId, string name)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        ClassOfferingId = classOfferingId;
        Name = name;
    }

    public static Section Create(int schoolId, int campusId, int classOfferingId, string name)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(classOfferingId);

        var trimmed = (name ?? string.Empty).Trim();
        ArgumentException.ThrowIfNullOrWhiteSpace(trimmed, nameof(name));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, NameMaxLength, nameof(name));

        return new Section(schoolId, campusId, classOfferingId, trimmed);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int ClassOfferingId { get; private set; }

    public string Name { get; private set; } = string.Empty;
}
