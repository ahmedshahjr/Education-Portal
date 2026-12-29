using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Parents.Common;

/// <summary>Who may use the parent portal (EDP-65, SEC-AUTHZ-04): an account that belongs to a person who is a parent.</summary>
internal static class ParentPersona
{
    /// <summary>The signed-in parent's person id. Any other account is refused with 403, never answered with an empty list.</summary>
    public static async Task<int> RequireAsync(
        IApplicationDbContext context,
        IIdentityService identityService,
        IUser user,
        CancellationToken cancellationToken)
    {
        var personId = await identityService.FindPersonIdOfAccountAsync(user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();

        if (!await context.UserDetails.AnyAsync(u => u.Id == personId && u.UserType == UserType.Parent, cancellationToken))
        {
            throw new ForbiddenAccessException();
        }

        return personId;
    }
}
