using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A student of a section (the table <c>SectionStudents</c>, EDP-33). A section's roster is the students of its class who are
/// in that section, and the daily register is taken per section. Owned by the school and covered by the tenant query filter (SEC-AUTHZ-03).
/// </summary>
public class SectionStudent : BaseAuditableEntity, ITenantOwned
{
    private SectionStudent()
    {
        // For EF Core.
    }

    private SectionStudent(int schoolId, int sectionId, int studentUserDetailsId)
    {
        SchoolId = schoolId;
        SectionId = sectionId;
        StudentUserDetailsId = studentUserDetailsId;
    }

    public static SectionStudent Create(int schoolId, int sectionId, int studentUserDetailsId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sectionId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentUserDetailsId);

        return new SectionStudent(schoolId, sectionId, studentUserDetailsId);
    }

    public int SchoolId { get; private set; }

    public int SectionId { get; private set; }

    public int StudentUserDetailsId { get; private set; }
}
