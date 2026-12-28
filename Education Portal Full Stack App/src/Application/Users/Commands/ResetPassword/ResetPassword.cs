using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;

namespace EducationPortal.Application.Users.Commands.ResetPassword;

/// <summary>
/// Sets a new password with the emailed reset link (EDP-51). Anonymous, because the person has no session. The new password
/// follows the password policy (SEC-AUTHN-03); a used or expired link is refused (ADR-004); the change ends every session
/// of the account (SEC-AUTHN-07) and is audited (SEC-LOG-03).
/// </summary>
public record ResetPasswordCommand
{
    public string UserId { get; init; } = string.Empty;

    public string Token { get; init; } = string.Empty;

    public string NewPassword { get; init; } = string.Empty;
}

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(c => c.UserId)
            .NotEmpty()
            .MaximumLength(450);

        RuleFor(c => c.Token)
            .NotEmpty()
            .MaximumLength(4096);

        RuleFor(c => c.NewPassword)
            .NotEmpty()
            .MinimumLength(PasswordRules.MinimumLength)
            .MaximumLength(PasswordRules.MaximumLength);
    }
}

public class ResetPasswordCommandHandler
{
    private readonly IIdentityService _identityService;
    private readonly ISecurityAuditLog _auditLog;

    public ResetPasswordCommandHandler(IIdentityService identityService, ISecurityAuditLog auditLog)
    {
        _identityService = identityService;
        _auditLog = auditLog;
    }

    public async Task Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        if (!await _identityService.IsPasswordResetTokenValidAsync(request.UserId, request.Token))
        {
            await Audit(request.UserId, SecurityAuditOutcome.Failure);
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure("Token", ValidationMessages.PasswordResetTokenInvalid)]);
        }

        var result = await _identityService.ResetPasswordAsync(request.UserId, request.Token, request.NewPassword);
        await Audit(request.UserId, result.Succeeded ? SecurityAuditOutcome.Success : SecurityAuditOutcome.Failure);

        if (!result.Succeeded)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(result.Errors.Select(e => new ValidationFailure("NewPassword", e)));
        }
    }

    private Task Audit(string userId, SecurityAuditOutcome outcome) =>
        _auditLog.WriteAsync(SecurityAuditEventType.PasswordReset, outcome, targetType: "User", targetId: userId);
}
