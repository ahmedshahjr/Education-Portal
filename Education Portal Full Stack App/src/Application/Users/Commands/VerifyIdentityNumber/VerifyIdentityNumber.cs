using System.Globalization;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Users.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Users.Commands.VerifyIdentityNumber;

/// <summary>
/// Marks a person's identity number as verified: the number was checked against the document (EDP-27). A person needs the
/// Staff module; a student (a person with a student profile) needs the Students module and the Edit right there, and any
/// other person needs the Edit right in Staff. An administrator needs neither right. Stores who verified and when, never the
/// number. Audited with the person's id, the verifier and the time (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.Staff)]
public record VerifyIdentityNumberCommand
{
    /// <summary>The person's public id.</summary>
    public Guid Id { get; init; }
}

public class VerifyIdentityNumberCommandValidator : AbstractValidator<VerifyIdentityNumberCommand>
{
    public VerifyIdentityNumberCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
    }
}

public class VerifyIdentityNumberCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly IRoleRights _roleRights;
    private readonly IModuleAccess _moduleAccess;
    private readonly TimeProvider _timeProvider;

    public VerifyIdentityNumberCommandHandler(
        IApplicationDbContext context,
        ISecurityAuditLog auditLog,
        ICurrentTenant tenant,
        IUser user,
        IRoleRights roleRights,
        IModuleAccess moduleAccess,
        TimeProvider timeProvider)
    {
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
        _user = user;
        _roleRights = roleRights;
        _moduleAccess = moduleAccess;
        _timeProvider = timeProvider;
    }

    public async Task Handle(VerifyIdentityNumberCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;

        // The tenant filter hides another school's people, so they are not found here.
        var person = await _context.UserDetails.FirstOrDefaultAsync(u => u.PublicId == request.Id, cancellationToken);
        Guard.Against.NotFound(request.Id, person);
        var profile = await _context.StudentProfiles.FirstOrDefaultAsync(s => s.UserDetailsId == person.Id, cancellationToken);

        var isAdministrator = _user.Roles?.Contains(Roles.Administrator) ?? false;
        if (!isAdministrator)
        {
            var module = profile is null ? ModuleCode.Staff : ModuleCode.Students;
            if (profile is not null && !await _moduleAccess.HasModuleAsync(schoolId, ModuleCode.Students, campusId: null, cancellationToken))
            {
                throw new ModuleNotEnabledException(ModuleCode.Students);
            }

            // An unresolved user is refused, never read as "no account" (fail closed).
            var userId = _user.Id ?? throw new ForbiddenAccessException();
            if (!await _roleRights.HasRightAsync(userId, schoolId, module, AccessRight.Edit, cancellationToken))
            {
                throw new ForbiddenAccessException();
            }
        }

        if (person.IdentityNumberEncrypted is null)
        {
            throw CalendarRules.Invalid(nameof(VerifyIdentityNumberCommand.Id), ValidationMessages.IdentityNumberNotSet);
        }

        var verifiedBy = _user.Id ?? throw new ForbiddenAccessException();
        var now = _timeProvider.GetUtcNow();
        person.VerifyIdentityNumber(verifiedBy, now);
        if (profile?.IdentityNumberEncrypted is not null)
        {
            profile.VerifyIdentityNumber(verifiedBy, now);
        }

        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.IdentityNumberVerified,
            SecurityAuditOutcome.Success,
            targetType: nameof(UserDetails),
            targetId: person.Id.ToString(CultureInfo.InvariantCulture));
    }
}
