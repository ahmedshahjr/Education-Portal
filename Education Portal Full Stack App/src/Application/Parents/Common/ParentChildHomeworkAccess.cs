using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Homework.Common;

namespace EducationPortal.Application.Parents.Common;

/// <summary>
/// The check behind a parent's view of the homework files of a linked child (EDP-64, safe defaults: parents may see a student's
/// homework file). The signed-in parent must be linked to the child with academic notices on, and the child must be enrolled in
/// the homework's class. Anything else is refused with 403.
/// </summary>
internal static class ParentChildHomeworkAccess
{
    /// <summary>Resolves the child and the homework, and returns their internal ids once the parent may see them.</summary>
    public static async Task<(int StudentId, int AssignmentId)> RequireChildHomeworkAsync(
        IApplicationDbContext context,
        IIdentityService identityService,
        IUser user,
        Guid studentPublicId,
        Guid assignmentPublicId,
        CancellationToken cancellationToken)
    {
        var parentId = await identityService.FindPersonIdOfAccountAsync(user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var studentId = await context.UserDetails.ResolveIdAsync(studentPublicId, cancellationToken);
        await ParentChildren.RequireAcademicLinkAsync(context, parentId, studentId, cancellationToken);

        var assignmentId = await context.Assignments.ResolveIdAsync(assignmentPublicId, cancellationToken);
        await HomeworkEnrolment.RequireEnrolledAsync(context, studentId, assignmentId, cancellationToken);

        return (studentId, assignmentId);
    }
}
