using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Homework.Common;

/// <summary>
/// The rule that a teacher publishes and edits homework only for a class they are assigned to a section of (EDP-61, EDP-30, EDP-33).
/// Administrators are not limited by it. Cover by an active substitute is not part of it yet: a substitute is tied to a timetable slot,
/// and a slot is not yet tied to a course.
/// </summary>
public static class HomeworkTeachingRules
{
    public static async Task EnsureTeachesClassAsync(
        IApplicationDbContext context,
        IIdentityService identityService,
        IUser user,
        int classOfferingId,
        CancellationToken cancellationToken)
    {
        if (CourseOwnership.IsAdministrator(user))
        {
            return;
        }

        var personId = await identityService.FindPersonIdOfAccountAsync(user.Id ?? string.Empty);
        if (personId is null)
        {
            throw new ForbiddenAccessException();
        }

        var teachesClass = await context.TeacherSectionAssignments.AsNoTracking()
            .Where(a => a.TeacherUserDetailsId == personId.Value)
            .Join(context.Sections.AsNoTracking(), a => a.SectionId, s => s.Id, (a, s) => s.ClassOfferingId)
            .AnyAsync(offering => offering == classOfferingId, cancellationToken);
        if (!teachesClass)
        {
            throw new ForbiddenAccessException();
        }
    }
}
