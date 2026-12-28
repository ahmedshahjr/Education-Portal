using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;

namespace EducationPortal.Application.StudentLeaves.Common;

/// <summary>
/// The students a homeroom teacher may decide leave for (EDP-63): the students on the roster of each section where the person is the
/// homeroom teacher. A section is matched by campus, class offering and section name. Tenant filters apply to every table.
/// </summary>
public static class HomeroomLeaveAccess
{
    public static IQueryable<int> HomeroomStudentIds(IApplicationDbContext context, int teacherUserDetailsId) =>
        from homeroom in context.HomeroomAssignments
        join section in context.Sections on new { homeroom.CampusId, homeroom.ClassOfferingId, homeroom.Section }
            equals new { section.CampusId, section.ClassOfferingId, Section = section.Name }
        join member in context.SectionStudents on section.Id equals member.SectionId
        where homeroom.TeacherUserDetailsId == teacherUserDetailsId
        select member.StudentUserDetailsId;
}
