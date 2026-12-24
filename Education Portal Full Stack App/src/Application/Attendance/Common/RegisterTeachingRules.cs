using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Attendance.Common;

/// <summary>
/// Who may take the daily register of a section (EDP-33, SEC-AUTHZ-04): an administrator, or a teacher assigned to the section
/// through <c>TeacherSectionAssignment</c>. A teacher not assigned to the section is refused.
/// </summary>
public static class RegisterTeachingRules
{
    public static async Task EnsureCanRegisterAsync(
        IApplicationDbContext context,
        IIdentityService identityService,
        IUser user,
        int sectionId,
        CancellationToken cancellationToken)
    {
        if (CourseOwnership.IsAdministrator(user))
        {
            return;
        }

        var personId = await identityService.FindPersonIdOfAccountAsync(user.Id ?? string.Empty);
        if (personId is not { } teacherId)
        {
            throw new ForbiddenAccessException();
        }

        var assigned = await context.TeacherSectionAssignments.AsNoTracking()
            .AnyAsync(a => a.SectionId == sectionId && a.TeacherUserDetailsId == teacherId, cancellationToken);
        if (!assigned)
        {
            throw new ForbiddenAccessException();
        }
    }
}
