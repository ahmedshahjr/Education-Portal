using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Timetable.Common;

/// <summary>
/// The temporary access of a substitute teacher (EDP-60, AGENTS.md section 2). A substitute who covers a lesson may teach its
/// class on the covered date only: access ends at 23:59 that day in the school's country time zone, which is the zone the
/// campuses keep their calendar in (a campus has no zone of its own). Nothing is granted to role rights or campus membership.
/// </summary>
public static class SubstituteAccess
{
    /// <summary>True when the person covers the given course's lesson on the date.</summary>
    public static Task<bool> CoversCourseOnAsync(
        IApplicationDbContext context, int personId, int courseId, DateOnly date, CancellationToken cancellationToken) =>
        CoveredCourses(context, personId, date).AnyAsync(course => course == courseId, cancellationToken);

    /// <summary>True when the person covers a lesson of the given class on the date.</summary>
    public static Task<bool> CoversClassOnAsync(
        IApplicationDbContext context, int personId, int classOfferingId, DateOnly date, CancellationToken cancellationToken) =>
        CoveredCourses(context, personId, date)
            .Join(context.Courses.AsNoTracking(), courseId => courseId, c => c.Id, (courseId, c) => c.ClassOfferingId)
            .AnyAsync(offering => offering == classOfferingId, cancellationToken);

    /// <summary>The ids of the courses whose lessons the person covers on the date.</summary>
    public static IQueryable<int> CoveredCourses(IApplicationDbContext context, int personId, DateOnly date) =>
        context.SubstituteAssignments.AsNoTracking()
            .Where(a => a.SubstituteUserDetailsId == personId && a.Status == SubstitutionStatus.Covered && a.Date == date)
            .Join(context.TimetableSlots.AsNoTracking(), a => a.TimetableSlotId, slot => slot.Id, (a, slot) => slot.CourseId);
}
