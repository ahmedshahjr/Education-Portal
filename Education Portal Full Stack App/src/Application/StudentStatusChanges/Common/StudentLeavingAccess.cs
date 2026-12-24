using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentStatusChanges.Common;

/// <summary>
/// Finds a student of the current school and checks a right on each campus the student is enrolled on (EDP-30). A student with
/// no enrolment is a 404, so the check never passes by default.
/// </summary>
public static class StudentLeavingAccess
{
    /// <summary>The student through the tenant-filtered query, so another school's student is a 404.</summary>
    public static async Task<StudentProfile> FindStudentAsync(IApplicationDbContext context, int schoolId, Guid studentId, CancellationToken cancellationToken) =>
        await context.StudentProfiles
            .Where(s => s.SchoolId == schoolId && s.UserDetails.PublicId == studentId)
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException(studentId.ToString(), nameof(StudentProfile));

    /// <summary>Checks the right on every campus the student is enrolled on and returns those campuses.</summary>
    public static async Task<List<int>> EnsureEnrolledCampusesAsync(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        int schoolId,
        StudentProfile profile,
        Guid studentId,
        AccessRight right,
        CancellationToken cancellationToken)
    {
        var campusIds = await (
            from enrolment in context.Enrolments
            join offering in context.ClassOfferings on enrolment.ClassOfferingId equals offering.Id
            where enrolment.SchoolId == schoolId && enrolment.StudentUserDetailsId == profile.UserDetailsId
            select offering.CampusId).Distinct().ToListAsync(cancellationToken);
        if (campusIds.Count == 0)
        {
            throw new NotFoundException(studentId.ToString(), nameof(StudentProfile));
        }

        foreach (var campusId in campusIds)
        {
            await campusAccess.EnsureCampusAsync(campusId, ModuleCode.Students, right, cancellationToken);
        }

        return campusIds;
    }
}
