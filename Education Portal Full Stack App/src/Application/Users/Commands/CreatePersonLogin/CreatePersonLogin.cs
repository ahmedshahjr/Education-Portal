using EducationPortal.Application.Common.Identity;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;

namespace EducationPortal.Application.Users.Commands.CreatePersonLogin;

/// <summary>
/// Gives an existing person of the school, such as an admitted student, a login account with a one-time password the person
/// replaces on first sign-in (EDP-64). A person has one account. No role is given here. Audited with ids only (SEC-LOG-03).
/// </summary>
[Authorize(Roles = Roles.Administrator, Module = ModuleCode.Staff)]
public record CreatePersonLoginCommand
{
    public Guid PersonId { get; init; }

    public string Email { get; init; } = string.Empty;

    public string OneTimePassword { get; init; } = string.Empty;
}

public class CreatePersonLoginCommandValidator : AbstractValidator<CreatePersonLoginCommand>
{
    public CreatePersonLoginCommandValidator(IIdentityService identityService)
    {
        RuleFor(c => c.Email)
            .NotEmpty()
            .MaximumLength(CreateUserDetailsCommandValidator.EmailMaxLength)
            .EmailAddress();

        RuleFor(c => c.Email)
            .MustAsync(async (email, _) => !await identityService.IsEmailTakenAsync(email.Trim()))
            .WithMessage(_ => ValidationMessages.EmailTaken)
            .When(c => !string.IsNullOrWhiteSpace(c.Email));

        RuleFor(c => c.OneTimePassword)
            .NotEmpty()
            .MinimumLength(PasswordRules.MinimumLength)
            .MaximumLength(PasswordRules.MaximumLength);
    }
}

public class CreatePersonLoginCommandHandler(
    IApplicationDbContext context,
    IIdentityService identityService,
    ISecurityAuditLog auditLog,
    ICurrentTenant tenant)
{
    public async Task Handle(CreatePersonLoginCommand request, CancellationToken cancellationToken)
    {
        var schoolId = tenant.SchoolId;

        // The school filter makes another school's person a 404 (SEC-AUTHZ-03).
        var person = await context.UserDetails.FirstOrDefaultAsync(u => u.PublicId == request.PersonId, cancellationToken);
        Guard.Against.NotFound(request.PersonId, person);

        if (await identityService.FindAccountIdOfPersonAsync(schoolId, person.Id) is not null)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                [new ValidationFailure(nameof(request.PersonId), ValidationMessages.PersonAlreadyHasLogin)]);
        }

        var (result, accountId) = await identityService.CreatePersonAccountAsync(schoolId, person.Id, request.Email.Trim(), request.OneTimePassword);
        if (!result.Succeeded)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(
                result.Errors.Select(e => new ValidationFailure(nameof(request.OneTimePassword), e)));
        }

        await auditLog.WriteAsync(SecurityAuditEventType.UserCreated, SecurityAuditOutcome.Success, targetType: "User", targetId: accountId);
    }
}
