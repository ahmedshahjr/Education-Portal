using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Homework.Common;

/// <summary>
/// Who may publish and edit homework for a course (EDP-61, EDP-30, EDP-33, AGENTS.md section 2): the teacher assigned to a section of
/// the course's class, or an active substitute covering one of the course's timetable slots today. Administrators are not limited.
/// </summary>
public static class HomeworkTeachingRules
{
    public static async Task EnsureCanTeachCourseAsync(
        IApplicationDbContext context,
        IIdentityService identityService,
        IUser user,
        int courseId,
        int classOfferingId,
        TimeProvider time,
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
        if (teachesClass)
        {
            return;
        }

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var coversCourse = await context.SubstituteAssignments.AsNoTracking()
            .Where(a => a.SubstituteUserDetailsId == personId.Value && a.Status == SubstitutionStatus.Covered && a.Date == today)
            .Join(context.TimetableSlots.AsNoTracking(), a => a.TimetableSlotId, slot => slot.Id, (a, slot) => slot.CourseId)
            .AnyAsync(course => course == courseId, cancellationToken);
        if (!coversCourse)
        {
            throw new ForbiddenAccessException();
        }
    }
}
