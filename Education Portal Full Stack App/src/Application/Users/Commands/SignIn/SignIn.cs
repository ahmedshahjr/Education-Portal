using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Modules.Common;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.ValueObjects;

namespace EducationPortal.Application.Users.Commands.SignIn;

/// <summary>
/// Signs a user in with an email or a normalised phone number, and a password. This is the one request that runs before sign-in
/// (SEC-AUTHN-01); its endpoint is rate limited and antiforgery protected, and every outcome is audited.
/// Only accounts of the school that owns the request's domain can sign in there (AGENTS.md section 2). On success the
/// answer carries the school's enabled modules, so the app can show its menu without another request.
/// </summary>
public record SignInCommand
{
    /// <summary>The account's email, or the person's international phone number (E.164, with a leading +).</summary>
    public string Identifier { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;
}

public class SignInCommandValidator : AbstractValidator<SignInCommand>
{
    /// <summary>An email address (it contains @), or a phone number in +country form (ContactRules.NormalizeE164).</summary>
    private static bool IsEmailOrInternationalPhone(string identifier)
    {
        var trimmed = identifier.Trim();
        return trimmed.Contains('@')
            ? ContactRules.IsValidEmail(trimmed)
            : ContactRules.NormalizeE164(trimmed) is not null;
    }

    public SignInCommandValidator()
    {
        // An email or a phone in +country form. The format is checked before any password, which says nothing about whether an
        // account exists; an unknown identifier that passes the format gets the same generic answer as a wrong password.
        RuleFor(c => c.Identifier)
            .NotEmpty()
            .MaximumLength(256)
            .Must(IsEmailOrInternationalPhone)
            .WithMessage(_ => ValidationMessages.SignInIdentifierInvalid);

        RuleFor(c => c.Password)
            .NotEmpty()
            .MaximumLength(PasswordRules.MaximumLength);
    }
}

/// <summary>
/// The answer to a sign-in: whether it succeeded and, on success, the modules the school may use (in catalogue order).
/// </summary>
public sealed record SignInOutcome(bool SignedIn, IReadOnlyList<ModuleCode> Modules)
{
    public static SignInOutcome Failed { get; } = new(false, []);
}

/// <summary>What the sign-in endpoint returns on success: the modules the school may use, in catalogue order.</summary>
public sealed record SignInResponse(IReadOnlyList<ModuleCode> Modules);

public class SignInCommandHandler
{
    private readonly IIdentityService _identityService;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;
    private readonly IApplicationDbContext _context;
    private readonly IModuleAccess _moduleAccess;

    public SignInCommandHandler(
        IIdentityService identityService,
        ISecurityAuditLog auditLog,
        ICurrentTenant tenant,
        IApplicationDbContext context,
        IModuleAccess moduleAccess)
    {
        _identityService = identityService;
        _auditLog = auditLog;
        _tenant = tenant;
        _context = context;
        _moduleAccess = moduleAccess;
    }

    public async Task<SignInOutcome> Handle(SignInCommand request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;

        var result = await _identityService.PasswordSignInAsync(schoolId, _tenant.IsMaster, request.Identifier, request.Password);
        var succeeded = result.Status == PasswordSignInStatus.Succeeded;

        var eventType = result.Status switch
        {
            PasswordSignInStatus.Succeeded => SecurityAuditEventType.SignInSucceeded,
            PasswordSignInStatus.LockedOut => SecurityAuditEventType.SignInLockedOut,
            PasswordSignInStatus.WrongSchool => SecurityAuditEventType.TenantMismatch,
            _ => SecurityAuditEventType.SignInFailed,
        };

        await _auditLog.WriteAsync(
            eventType,
            succeeded ? SecurityAuditOutcome.Success : SecurityAuditOutcome.Failure,
            actorUserId: result.UserId,
            targetType: "User",
            targetId: result.UserId);

        if (!succeeded)
        {
            return SignInOutcome.Failed;
        }

        // A school without a domain signs in on the master tenant's domain but acts as its own school, so the answer lists its
        // modules, not the master's.
        var modules = result.HostedSchoolId is { } hostedSchoolId
            ? await EnabledModules.ForTenantAsync(_context, _moduleAccess, hostedSchoolId, isMaster: false, cancellationToken)
            : await EnabledModules.ForTenantAsync(_context, _moduleAccess, schoolId, _tenant.IsMaster, cancellationToken);
        return new SignInOutcome(true, modules);
    }
}
