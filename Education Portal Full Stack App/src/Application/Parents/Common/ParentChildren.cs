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
    public static Task<ParentStudent> RequireAcademicLinkAsync(
        IApplicationDbContext context,
        int parentId,
        int studentId,
        CancellationToken cancellationToken) =>
        RequireLinkAsync(context, parentId, studentId, link => link.ReceivesAcademicNotices, cancellationToken);

    /// <summary>
    /// The link between the parent and the child, for a parent who may see the child's fees (EDP-66). Refused with 403 unless the
    /// link has financial notices switched on (<see cref="ParentStudent.ReceivesFinancialNotices"/>).
    /// </summary>
    public static Task<ParentStudent> RequireFinancialLinkAsync(
        IApplicationDbContext context,
        int parentId,
        int studentId,
        CancellationToken cancellationToken) =>
        RequireLinkAsync(context, parentId, studentId, link => link.ReceivesFinancialNotices, cancellationToken);

    /// <summary>
    /// The link between the parent and the child, for any linked parent (EDP-65), such as sending a leave request. Refused with 403
    /// when there is no link at all.
    /// </summary>
    public static Task<ParentStudent> RequireAnyLinkAsync(
        IApplicationDbContext context,
        int parentId,
        int studentId,
        CancellationToken cancellationToken) =>
        RequireLinkAsync(context, parentId, studentId, _ => true, cancellationToken);

    private static async Task<ParentStudent> RequireLinkAsync(
        IApplicationDbContext context,
        int parentId,
        int studentId,
        Func<ParentStudent, bool> receives,
        CancellationToken cancellationToken)
    {
        var link = await context.ParentStudents
            .AsNoTracking()
            .SingleOrDefaultAsync(l => l.ParentUserDetailsId == parentId && l.StudentUserDetailsId == studentId, cancellationToken);

        if (link is null || !receives(link))
        {
            throw new ForbiddenAccessException();
        }

        return link;
    }
}
