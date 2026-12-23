using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Attendance.Common;

/// <summary>
/// Who may take the daily register of a course (EDP-33, SEC-AUTHZ-04): an administrator, or the course's teacher who is also assigned
/// to a section of the course's class through <c>TeacherSectionAssignment</c>. The register is kept per course, so the section gate
/// is at class level: a teacher with no section in the class is refused even for their own course.
/// </summary>
public static class RegisterTeachingRules
{
    public static async Task EnsureCanRegisterAsync(
        IApplicationDbContext context,
        IIdentityService identityService,
        IUser user,
        int courseTeacherUserDetailsId,
        int classOfferingId,
        CancellationToken cancellationToken)
    {
        if (CourseOwnership.IsAdministrator(user))
        {
            return;
        }

        var personId = await identityService.FindPersonIdOfAccountAsync(user.Id ?? string.Empty);
        if (personId != courseTeacherUserDetailsId)
        {
            throw new ForbiddenAccessException();
        }

        var assignedToClass = await context.TeacherSectionAssignments.AsNoTracking()
            .Where(a => a.TeacherUserDetailsId == courseTeacherUserDetailsId)
            .Join(context.Sections.AsNoTracking(), a => a.SectionId, s => s.Id, (a, s) => s.ClassOfferingId)
            .AnyAsync(offering => offering == classOfferingId, cancellationToken);
        if (!assignedToClass)
        {
            throw new ForbiddenAccessException();
        }
    }
}
