using EducationPortal.Application.Common.Interfaces;

namespace EducationPortal.Application.SchoolRoles.Common;

/// <summary>
/// Whether a signed-in account holds the school's built-in Principal role (<see cref="BuiltInRoles.Principal"/>). The
/// Principal may change a verified identity number with a reason (EDP-27) and sees that right in the app (GetMyRights).
/// The school is the one the request's host resolves to, so another school's Principal role never counts.
/// </summary>
public static class PrincipalRole
{
    public static async Task<bool> HeldByAsync(IApplicationDbContext context, int schoolId, string? userId, CancellationToken cancellationToken)
    {
        if (userId is null)
        {
            return false;
        }

        return await context.AccountRoles
            .Where(a => a.SchoolId == schoolId && a.UserId == userId)
            .Join(context.SchoolRoles, a => a.SchoolRoleId, r => r.Id, (a, r) => r.Name)
            .AnyAsync(name => name == BuiltInRoles.Principal, cancellationToken);
    }
}
