using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// Assigns a teacher to a section (the table <c>TeacherSectionAssignments</c>). A teacher sees and marks only the sections
/// assigned to them (EDP-33, SEC-AUTHZ-04). Owned by the school and covered by the tenant query filter (SEC-AUTHZ-03).
/// </summary>
public class TeacherSectionAssignment : BaseAuditableEntity, ITenantOwned
{
    private TeacherSectionAssignment()
    {
        // For EF Core.
    }

    private TeacherSectionAssignment(int schoolId, int sectionId, int teacherUserDetailsId)
    {
        SchoolId = schoolId;
        SectionId = sectionId;
        TeacherUserDetailsId = teacherUserDetailsId;
    }

    public static TeacherSectionAssignment Create(int schoolId, int sectionId, int teacherUserDetailsId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sectionId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(teacherUserDetailsId);

        return new TeacherSectionAssignment(schoolId, sectionId, teacherUserDetailsId);
    }

    public int SchoolId { get; private set; }

    public int SectionId { get; private set; }

    public int TeacherUserDetailsId { get; private set; }
}
