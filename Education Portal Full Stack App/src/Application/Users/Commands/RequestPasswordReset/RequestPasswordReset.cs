using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Users.Common;
using EducationPortal.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace EducationPortal.Application.Users.Commands.RequestPasswordReset;

/// <summary>
/// Sends a password reset link to the account that an email or an E.164 phone of this school names (EDP-51). The answer is
/// the same whether or not an account matches, so the response never shows which identifiers exist (no account enumeration).
/// The link is valid for 30 minutes and works once: changing the password ends it. Every request is audited, without the
/// identifier (SEC-LOG-03, SEC-PII).
/// </summary>
public record RequestPasswordResetCommand
{
    /// <summary>The account's email, or the person's international phone number (E.164, with a leading +).</summary>
    public string Identifier { get; init; } = string.Empty;
}

public class RequestPasswordResetCommandValidator : AbstractValidator<RequestPasswordResetCommand>
{
    public RequestPasswordResetCommandValidator()
    {
        RuleFor(c => c.Identifier)
            .NotEmpty()
            .MaximumLength(256)
            .Must(LoginIdentifier.IsValid)
            .WithMessage(_ => ValidationMessages.SignInIdentifierInvalid);
    }
}

public class RequestPasswordResetCommandHandler
{
    private const string Subject = "Reset your password";

    private readonly ICurrentTenant _tenant;
    private readonly IIdentityService _identityService;
    private readonly IRequestOrigin _requestOrigin;
    private readonly IEmailSender _emailSender;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ILogger<RequestPasswordResetCommandHandler> _logger;

    public RequestPasswordResetCommandHandler(
        ICurrentTenant tenant,
        IIdentityService identityService,
        IRequestOrigin requestOrigin,
        IEmailSender emailSender,
        ISecurityAuditLog auditLog,
        ILogger<RequestPasswordResetCommandHandler> logger)
    {
        _tenant = tenant;
        _identityService = identityService;
        _requestOrigin = requestOrigin;
        _emailSender = emailSender;
        _auditLog = auditLog;
        _logger = logger;
    }

    public async Task Handle(RequestPasswordResetCommand request, CancellationToken cancellationToken)
    {
        var account = await _identityService.FindPasswordResetAccountAsync(_tenant.SchoolId, _tenant.IsMaster, request.Identifier.Trim());

        await _auditLog.WriteAsync(
            SecurityAuditEventType.PasswordResetRequested,
            SecurityAuditOutcome.Success,
            targetType: "User",
            targetId: account?.UserId);

        if (account is null)
        {
            return; // the same answer as a found account, so the response does not show whether one exists
        }

        var token = await _identityService.GeneratePasswordResetTokenAsync(account.UserId);

        // The token is in the fragment, which browsers never send to the server, so it stays out of request logs.
        var link = $"{_requestOrigin.Origin}/reset-password#userId={Uri.EscapeDataString(account.UserId)}&token={Uri.EscapeDataString(token)}";
        var body = $"Use this link to choose a new password. It works once and expires in 30 minutes.\n\n{link}\n\n"
            + "If you did not ask for this, ignore this email. Your password has not changed.";

        try
        {
            await _emailSender.SendAsync(account.Email, Subject, body, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The answer stays the same, so a failed send is not visible to whoever asked. It is logged with the id only.
            _logger.LogError(exception, "The password reset email could not be sent for user {UserId}", account.UserId);
        }
    }
}
