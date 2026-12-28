using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Homework.Common;

/// <summary>The check behind a student's own view of a homework's files (EDP-61, EDP-64).</summary>
public static class StudentHomeworkAccess
{
    /// <summary>Resolves the homework and returns its internal id once the student may see it: the campus is in reach and the student is enrolled in its class.</summary>
    public static async Task<int> RequireOwnAssignmentAsync(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        int personId,
        Guid assignmentPublicId,
        CancellationToken cancellationToken)
    {
        var assignmentId = await context.Assignments.ResolveIdAsync(assignmentPublicId, cancellationToken);
        var assignment = await context.Assignments.SingleAsync(a => a.Id == assignmentId, cancellationToken);
        await campusAccess.EnsureCampusAsync(assignment.CampusId, ModuleCode.Lms, AccessRight.View, cancellationToken);
        await HomeworkEnrolment.RequireEnrolledAsync(context, personId, assignmentId, cancellationToken);

        return assignmentId;
    }
}
