using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Communication.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Timetable.Substitutes;

/// <summary>
/// The in-app alerts of substitute cover (EDP-60, T-011), saved in the same save as the change that causes them: the substitute
/// is told when a lesson is assigned to them, and the approver of a leave is told how many of its lessons have no substitute.
/// Both are written in the school's language (ADR-005) and name no student.
/// </summary>
public static class SubstituteAlerts
{
    public static async Task QueueAssignedAsync(
        IApplicationDbContext context,
        IIdentityService identityService,
        int schoolId,
        SubstituteAssignment assignment,
        string courseName,
        TimeOnly start,
        TimeOnly end,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var account = await identityService.FindAccountIdOfPersonAsync(schoolId, assignment.SubstituteUserDetailsId);
        if (account is null)
        {
            return;
        }

        var language = await SchoolLanguage.ForSchoolAsync(context, schoolId, cancellationToken);
        var (subject, body) = SubstituteMessages.SubstituteAssigned(language, courseName, assignment.Date, start, end);
        context.OutboxMessages.Add(OutboxMessage.Queue(
            schoolId, account, OutboxChannel.InApp, subject, body, $"substitute:{assignment.PublicId:N}", now, campusId: assignment.CampusId));
    }

    /// <summary>Queues the alert to the approver when the approved leave leaves lessons of the teacher without a substitute.</summary>
    public static async Task QueueUncoveredAsync(
        IApplicationDbContext context,
        int schoolId,
        int campusId,
        int teacherId,
        string teacherName,
        DateOnly from,
        DateOnly to,
        string approverAccountId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var lessons = await UncoveredLessonCountAsync(context, schoolId, teacherId, from, to, cancellationToken);
        if (lessons == 0)
        {
            return;
        }

        var language = await SchoolLanguage.ForSchoolAsync(context, schoolId, cancellationToken);
        var (subject, body) = SubstituteMessages.UncoveredPeriods(language, teacherName, from, to, lessons);
        context.OutboxMessages.Add(OutboxMessage.Queue(
            schoolId, approverAccountId, OutboxChannel.InApp, subject, body, $"uncovered:{teacherId}:{from:yyyyMMdd}", now, campusId: campusId));
    }

    /// <summary>The lessons of the teacher in the range that have no covering substitute on their day.</summary>
    public static async Task<int> UncoveredLessonCountAsync(
        IApplicationDbContext context, int schoolId, int teacherId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var lessons = await context.TimetableSlots.AsNoTracking()
            .Where(s => s.SchoolId == schoolId)
            .Join(
                context.Courses.AsNoTracking().Where(c => c.TeacherUserDetailsId == teacherId),
                s => s.CourseId,
                c => c.Id,
                (s, c) => new { s.Id, s.Day })
            .ToListAsync(cancellationToken);
        if (lessons.Count == 0)
        {
            return 0;
        }

        var covered = (await context.SubstituteAssignments.AsNoTracking()
            .Where(a => a.SchoolId == schoolId && a.Status == SubstitutionStatus.Covered && a.Date >= from && a.Date <= to)
            .Select(a => new { a.TimetableSlotId, a.Date })
            .ToListAsync(cancellationToken))
            .Select(a => (a.TimetableSlotId, a.Date))
            .ToHashSet();

        var count = 0;
        for (var day = from; day <= to; day = day.AddDays(1))
        {
            var weekday = SubstituteRules.ToWeekday(day);
            count += lessons.Count(l => l.Day == weekday && !covered.Contains((l.Id, day)));
        }

        return count;
    }
}
