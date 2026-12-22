using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Users.Dtos;
using EducationPortal.Domain.Entities;

namespace EducationPortal.Application.Parents.Common;

/// <summary>The students linked to a parent, by name. Both sides are filtered by the school (SEC-AUTHZ-03).</summary>
internal static class ParentChildren
{
    public static Task<List<UserDetailsDto>> ListAsync(IApplicationDbContext context, int parentId, CancellationToken cancellationToken) =>
        context.ParentStudents
            .AsNoTracking()
            .Where(l => l.ParentUserDetailsId == parentId)
            .Join(context.UserDetails.AsNoTracking(), l => l.StudentUserDetailsId, u => u.Id, (l, u) => u)
            .OrderBy(u => u.LastName)
            .ThenBy(u => u.FirstName)
            .Select(u => new UserDetailsDto(u.PublicId, u.FirstName, u.MiddleName, u.LastName, u.UserType, u.Phone))
            .ToListAsync(cancellationToken);

    /// <summary>
    /// The link between the parent and the child, for a parent who may see the child's academic records (EDP-65). A parent
    /// with no link, or whose link has academic notices switched off (<see cref="ParentStudent.ReceivesAcademicNotices"/>),
    /// is refused with 403, so a guessed student id reveals nothing.
    /// </summary>
    public static async Task<ParentStudent> RequireAcademicLinkAsync(
        IApplicationDbContext context,
        int parentId,
        int studentId,
        CancellationToken cancellationToken)
    {
        var link = await context.ParentStudents
            .AsNoTracking()
            .SingleOrDefaultAsync(l => l.ParentUserDetailsId == parentId && l.StudentUserDetailsId == studentId, cancellationToken);

        if (link is null || !link.ReceivesAcademicNotices)
        {
            throw new ForbiddenAccessException();
        }

        return link;
    }
}
