using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Timetable.Substitutes;

/// <summary>
/// The rules of substitute teaching (EDP-60), shared by the list, the candidates and the assignment. A lesson needs cover on a
/// date only when its teacher has approved leave that day and the lesson falls on a day of the school week that is taught
/// (not a holiday of the campus). Times clash when they overlap on the same date.
/// </summary>
internal static class SubstituteRules
{
    /// <summary>The weekday of a date as the timetable names it (Monday = 1).</summary>
    public static Weekday ToWeekday(DateOnly date) => (Weekday)((((int)date.DayOfWeek) + 6) % 7 + 1);

    /// <summary>True when the teacher has approved leave covering the date.</summary>
    public static Task<bool> IsOnApprovedLeaveAsync(IApplicationDbContext context, int userDetailsId, DateOnly date, CancellationToken cancellationToken) =>
        context.LeaveApplications.AnyAsync(
            l => l.UserDetailsId == userDetailsId
                && l.Status == LeaveStatus.Approved
                && l.StartDate <= date
                && l.EndDate >= date,
            cancellationToken);

    /// <summary>True when the substitute's own timetable has a lesson on that weekday that overlaps the given times.</summary>
    public static Task<bool> HasTeachingClashAsync(
        IApplicationDbContext context, int teacherId, Weekday day, TimeOnly start, TimeOnly end, CancellationToken cancellationToken) =>
        (from slot in context.TimetableSlots.AsNoTracking()
         join course in context.Courses.AsNoTracking() on slot.CourseId equals course.Id
         where course.TeacherUserDetailsId == teacherId && slot.Day == day && slot.Start < end && start < slot.End
         select slot.Id).AnyAsync(cancellationToken);

    /// <summary>True when the teacher already covers an overlapping lesson on that date.</summary>
    public static Task<bool> HasSubstitutionClashAsync(
        IApplicationDbContext context, int substituteId, DateOnly date, TimeOnly start, TimeOnly end, CancellationToken cancellationToken) =>
        (from assignment in context.SubstituteAssignments.AsNoTracking()
         join slot in context.TimetableSlots.AsNoTracking() on assignment.TimetableSlotId equals slot.Id
         where assignment.SubstituteUserDetailsId == substituteId
            && assignment.Date == date
            && assignment.Status == SubstitutionStatus.Covered
            && slot.Start < end && start < slot.End
         select assignment.Id).AnyAsync(cancellationToken);
}
