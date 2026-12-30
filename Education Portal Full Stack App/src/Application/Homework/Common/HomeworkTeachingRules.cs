using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Time;
using EducationPortal.Application.Timetable.Common;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Homework.Common;

/// <summary>
/// Who may publish and edit homework for a course (EDP-61, EDP-30, EDP-33, AGENTS.md section 2): a teacher assigned to a section of
/// the course's class, or an active substitute covering a lesson of the course on the date (EDP-60). Administrators are not
/// limited. Grading stays with the course's teacher (CourseOwnership).
/// </summary>
public static class HomeworkTeachingRules
{
    public static async Task EnsureCanTeachCourseAsync(
        IApplicationDbContext context,
        IIdentityService identityService,
        IUser user,
        int courseId,
        TimeProvider clock,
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

        var course = await context.Courses.AsNoTracking()
            .Where(c => c.Id == courseId)
            .Select(c => new { c.SchoolId, c.ClassOfferingId })
            .SingleAsync(cancellationToken);

        var teachesClass = await context.TeacherSectionAssignments.AsNoTracking()
            .Where(a => a.TeacherUserDetailsId == teacherId)
            .Join(context.Sections.AsNoTracking(), a => a.SectionId, s => s.Id, (a, s) => s.ClassOfferingId)
            .AnyAsync(offering => offering == course.ClassOfferingId, cancellationToken);
        if (teachesClass)
        {
            return;
        }

        var today = await SchoolDate.TodayAsync(context, clock, course.SchoolId, cancellationToken);
        if (!await SubstituteAccess.CoversCourseOnAsync(context, teacherId, courseId, today, cancellationToken))
        {
            throw new ForbiddenAccessException();
        }
    }

    /// <summary>
    /// Who may read, grade and manage the homework of a course (EDP-61): the course's own teacher, or an active substitute
    /// covering a lesson of the course today (EDP-60), or an administrator. Unlike <see cref="EnsureCanTeachCourseAsync"/>, a
    /// teacher of another section of the same class is refused, as grading belongs to the course's teacher.
    /// </summary>
    public static async Task EnsureCanGradeCourseAsync(
        IApplicationDbContext context,
        IIdentityService identityService,
        IUser user,
        int courseId,
        TimeProvider clock,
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

        var course = await context.Courses.AsNoTracking()
            .Where(c => c.Id == courseId)
            .Select(c => new { c.SchoolId, c.TeacherUserDetailsId })
            .SingleAsync(cancellationToken);
        if (course.TeacherUserDetailsId == teacherId)
        {
            return;
        }

        var today = await SchoolDate.TodayAsync(context, clock, course.SchoolId, cancellationToken);
        if (!await SubstituteAccess.CoversCourseOnAsync(context, teacherId, courseId, today, cancellationToken))
        {
            throw new ForbiddenAccessException();
        }
    }

    /// <summary>
    /// The courses whose homework the user may read and manage, the list form of <see cref="EnsureCanGradeCourseAsync"/>: the
    /// courses they teach and those they cover as a substitute today. Null means every course (an administrator).
    /// </summary>
    public static async Task<IReadOnlyList<int>?> GradableCourseIdsAsync(
        IApplicationDbContext context,
        IIdentityService identityService,
        IUser user,
        int schoolId,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (CourseOwnership.IsAdministrator(user))
        {
            return null;
        }

        var personId = await identityService.FindPersonIdOfAccountAsync(user.Id ?? string.Empty);
        if (personId is not { } teacherId)
        {
            throw new ForbiddenAccessException();
        }

        var today = await SchoolDate.TodayAsync(context, clock, schoolId, cancellationToken);
        var taught = await context.Courses.AsNoTracking()
            .Where(c => c.TeacherUserDetailsId == teacherId)
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);
        var covered = await SubstituteAccess.CoveredCourses(context, teacherId, today).ToListAsync(cancellationToken);
        return taught.Union(covered).ToList();
    }
}
