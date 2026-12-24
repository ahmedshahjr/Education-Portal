using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;

namespace EducationPortal.Application.Homework.Common;

/// <summary>The check that a student is enrolled in the class a homework belongs to (EDP-61, EDP-64).</summary>
public static class HomeworkEnrolment
{
    /// <summary>Refuses with 403 unless the student is enrolled in the class of the homework's course.</summary>
    public static async Task RequireEnrolledAsync(IApplicationDbContext context, int studentId, int assignmentId, CancellationToken cancellationToken)
    {
        var classOfferingId = await context.Assignments
            .Where(a => a.Id == assignmentId)
            .Join(context.Courses, a => a.CourseId, c => c.Id, (a, c) => c.ClassOfferingId)
            .SingleAsync(cancellationToken);
        var enrolled = await context.Enrolments.AnyAsync(
            e => e.StudentUserDetailsId == studentId && e.ClassOfferingId == classOfferingId, cancellationToken);
        if (!enrolled)
        {
            throw new ForbiddenAccessException();
        }
    }
}
