using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Time;
using EducationPortal.Application.Timetable.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Attendance.Common;

/// <summary>
/// Who may take the daily register of a section (EDP-33, SEC-AUTHZ-04): an administrator, whoever holds the Approve right on the campus, a teacher assigned to the section
/// through <c>TeacherSectionAssignment</c>, or a substitute covering a lesson of the section's class on that date (EDP-60).
/// Any other teacher is refused.
/// </summary>
public static class RegisterTeachingRules
{
    public static async Task EnsureCanRegisterAsync(
        IApplicationDbContext context,
        IIdentityService identityService,
        IUser user,
        int sectionId,
        ICampusAccess campusAccess,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (CourseOwnership.IsAdministrator(user))
        {
            return;
        }

        var section = await context.Sections.AsNoTracking()
            .Where(s => s.Id == sectionId)
            .Select(s => new { s.SchoolId, s.CampusId, s.ClassOfferingId })
            .SingleAsync(cancellationToken);

        // Whoever may approve the campus's registers (a principal) may open any of them.
        var approvable = await campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Attendance, AccessRight.Approve, cancellationToken);
        if (approvable is null || approvable.Contains(section.CampusId))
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
        if (assigned)
        {
            return;
        }

        var today = await SchoolDate.TodayAsync(context, clock, section.SchoolId, cancellationToken);
        if (!await SubstituteAccess.CoversClassOnAsync(context, teacherId, section.ClassOfferingId, today, cancellationToken))
        {
            throw new ForbiddenAccessException();
        }
    }
}
