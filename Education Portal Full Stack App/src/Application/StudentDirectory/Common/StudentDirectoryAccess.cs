using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentDirectory.Common;

/// <summary>
/// Limits a teacher to the students on the rosters of their own sections (EDP-30). Administrators are not limited. A user who
/// is not a teacher is limited by campus only, as before. A teacher with no section sees no one.
/// </summary>
public static class StudentDirectoryAccess
{
    /// <returns>The student ids the user may see through their sections, or null when the user is not limited to sections.</returns>
    public static async Task<IReadOnlyList<int>?> TeacherRosterStudentIdsAsync(
        IApplicationDbContext context,
        IIdentityService identityService,
        IUser user,
        CancellationToken cancellationToken)
    {
        if (CourseOwnership.IsAdministrator(user))
        {
            return null;
        }

        var personId = await identityService.FindPersonIdOfAccountAsync(user.Id ?? string.Empty);
        if (personId is null)
        {
            return null;
        }

        var isTeacher = await context.UserDetails.AsNoTracking()
            .AnyAsync(u => u.Id == personId.Value && u.UserType == UserType.Teacher, cancellationToken);
        if (!isTeacher)
        {
            return null;
        }

        var teacherId = personId.Value;
        var sectionIds = context.TeacherSectionAssignments.AsNoTracking()
            .Where(a => a.TeacherUserDetailsId == teacherId)
            .Select(a => a.SectionId);

        // Rosters are small, so the ids are read once here and checked in memory by the caller.
        return await context.SectionStudents.AsNoTracking()
            .Where(r => sectionIds.Contains(r.SectionId))
            .Select(r => r.StudentUserDetailsId)
            .ToListAsync(cancellationToken);
    }
}
