using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Common.Security;

/// <summary>
/// Keeps each personal portal to the kind of person it is for (EDP-18). The student portal is for a linked student who has not left
/// the school: everyone else, administrators included, is refused (there is no preview). The teacher portal is for a linked
/// staff member (principal, teacher or other staff): a student, a parent or an account with no person, such as the school's
/// owner, is refused. It reads no rights: those are checked by <see cref="RequestAuthorizer"/>.
/// </summary>
public interface IPortalPersonaRule
{
    Task EnsureMayOpenAsync(Type requestType, CancellationToken cancellationToken);
}

public sealed class PortalPersonaRule : IPortalPersonaRule
{
    private const string StudentPortal = "EducationPortal.Application.StudentPortal.";
    private const string TeacherPortal = "EducationPortal.Application.TeacherPortal.";

    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public PortalPersonaRule(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task EnsureMayOpenAsync(Type requestType, CancellationToken cancellationToken)
    {
        var studentPortal = requestType.FullName!.StartsWith(StudentPortal, StringComparison.Ordinal);
        if (!studentPortal && !requestType.FullName.StartsWith(TeacherPortal, StringComparison.Ordinal))
        {
            return;
        }

        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id!);
        var userType = await _context.UserDetails
            .Where(u => u.Id == personId)
            .Select(u => (UserType?)u.UserType)
            .SingleOrDefaultAsync(cancellationToken);

        var allowed = studentPortal
            ? userType == UserType.Student && !await HasLeftAsync(personId!.Value, cancellationToken)
            : userType is UserType.Principal or UserType.Teacher or UserType.Staff;
        if (!allowed)
        {
            throw new ForbiddenAccessException();
        }
    }

    private Task<bool> HasLeftAsync(int personId, CancellationToken cancellationToken) =>
        _context.StudentProfiles.AnyAsync(
            p => p.UserDetailsId == personId
                && (p.Status == StudentStatus.Withdrawn || p.Status == StudentStatus.TransferredOut || p.Status == StudentStatus.Graduated),
            cancellationToken);
}
