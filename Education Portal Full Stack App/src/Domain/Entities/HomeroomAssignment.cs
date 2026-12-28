using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A homeroom section of a class offering on one campus, and the teacher who is its homeroom teacher (EDP-63, table
/// <c>academics.HomeroomAssignments</c>). One assignment per school, campus, class offering and section letter.
/// </summary>
public class HomeroomAssignment : BaseAuditableEntity, ITenantOwned
{
    public const int SectionMaxLength = 10;

    private HomeroomAssignment()
    {
        // For EF Core.
        Section = string.Empty;
    }

    private HomeroomAssignment(int schoolId, int campusId, int classOfferingId, string section, int teacherUserDetailsId)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        ClassOfferingId = classOfferingId;
        Section = section;
        TeacherUserDetailsId = teacherUserDetailsId;
    }

    public static HomeroomAssignment Create(int schoolId, int campusId, int classOfferingId, string section, int teacherUserDetailsId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(classOfferingId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(teacherUserDetailsId);

        var trimmed = section?.Trim() ?? string.Empty;
        if (trimmed.Length is 0 or > SectionMaxLength)
        {
            throw new ArgumentException($"The section must be between 1 and {SectionMaxLength} characters.", nameof(section));
        }

        return new HomeroomAssignment(schoolId, campusId, classOfferingId, trimmed, teacherUserDetailsId);
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int ClassOfferingId { get; private set; }

    /// <summary>The section letter or name, such as <c>A</c>.</summary>
    public string Section { get; private set; }

    public int TeacherUserDetailsId { get; private set; }
}
