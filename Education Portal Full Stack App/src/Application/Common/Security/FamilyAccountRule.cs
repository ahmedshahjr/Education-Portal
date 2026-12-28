using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Common.Security;

/// <summary>
/// Keeps students and parents out of the staff use cases (EDP-18, EDP-19). Their built-in roles hold View rights so that
/// their own portals work, and a right alone does not say whose records may be read: without this rule a parent could list
/// every student, or a student read a whole mark sheet. A request that names a role right is therefore refused for a
/// student or parent account unless it belongs to one of the two family portals, which check the link to the child or
/// limit the answer to the caller themselves.
/// </summary>
public interface IFamilyAccountRule
{
    Task EnsureMayRunAsync(Type requestType, CancellationToken cancellationToken);
}

public sealed class FamilyAccountRule : IFamilyAccountRule
{
    private static readonly string[] FamilyPortals =
    [
        "EducationPortal.Application.Parents.",
        "EducationPortal.Application.StudentPortal.",
    ];

    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public FamilyAccountRule(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task EnsureMayRunAsync(Type requestType, CancellationToken cancellationToken)
    {
        if (FamilyPortals.Any(portal => requestType.FullName!.StartsWith(portal, StringComparison.Ordinal)))
        {
            return;
        }

        // An account with no person is a staff account made before people were linked.
        if (await _identityService.FindPersonIdOfAccountAsync(_user.Id!) is not { } personId)
        {
            return;
        }

        if (await _context.UserDetails.AnyAsync(u => u.Id == personId && (u.UserType == UserType.Student || u.UserType == UserType.Parent), cancellationToken))
        {
            throw new ForbiddenAccessException();
        }
    }
}
