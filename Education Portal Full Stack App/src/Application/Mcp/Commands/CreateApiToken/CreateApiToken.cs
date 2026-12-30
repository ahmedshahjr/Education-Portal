using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using ValidationException = EducationPortal.Application.Common.Exceptions.ValidationException;

namespace EducationPortal.Application.Mcp.Commands.CreateApiToken;

[Authorize]
public record CreateApiTokenCommand
{
    public string Name { get; init; } = string.Empty;

    public int ExpiresInDays { get; init; } = ApiToken.DefaultLifetimeDays;

    public IReadOnlyList<McpScope> Scopes { get; init; } = [McpScope.Read];

    public IReadOnlyList<Guid> CampusIds { get; init; } = [];

    /// <summary>The signed-in account's password again (step-up). Never stored or logged.</summary>
    public string CurrentPassword { get; init; } = string.Empty;
}

public class CreateApiTokenCommandValidator : AbstractValidator<CreateApiTokenCommand>
{
    public const int MaxCampuses = 100;
    public const int MaxPasswordLength = 128;

    public CreateApiTokenCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(ApiToken.NameMaxLength);
        RuleFor(c => c.ExpiresInDays).InclusiveBetween(1, ApiToken.MaxLifetimeDays);
        RuleFor(c => c.CampusIds).NotNull();
        RuleFor(c => c.CampusIds.Count).LessThanOrEqualTo(MaxCampuses).When(c => c.CampusIds is not null);
        RuleForEach(c => c.CampusIds).NotEmpty();
        RuleFor(c => c.Scopes)
            .Must(scopes => scopes is not null && scopes.Contains(McpScope.Read) && !scopes.Contains(McpScope.WriteDraft))
            .WithMessage(_ => ValidationMessages.ApiTokenScopes);
        RuleForEach(c => c.Scopes).IsInEnum();
        RuleFor(c => c.CurrentPassword).NotEmpty().MaximumLength(MaxPasswordLength);
    }
}

public class CreateApiTokenCommandHandler(
    IApplicationDbContext context,
    ICurrentTenant tenant,
    IApiTokenOwnerRule ownerRule,
    IMcpSwitches switches,
    IPasswordStepUp stepUp,
    ICampusAccess campusAccess,
    IApiTokenVersions versions,
    ISecurityAuditLog audit,
    TimeProvider timeProvider)
{
    public async Task<CreatedApiTokenDto> Handle(CreateApiTokenCommand request, CancellationToken cancellationToken)
    {
        var userId = await ownerRule.EnsureStaffAsync(cancellationToken);
        var schoolId = tenant.SchoolId;

        if (!await switches.IsAllowedAsync(schoolId, cancellationToken))
        {
            throw Refused(nameof(request.Name), ValidationMessages.ApiTokenMcpOff);
        }

        if (!await stepUp.ConfirmAsync(userId, request.CurrentPassword))
        {
            throw Refused(nameof(request.CurrentPassword), ValidationMessages.ApiTokenWrongPassword);
        }

        var now = timeProvider.GetUtcNow();
        await EnsureBelowLimitsAsync(userId, now, cancellationToken);
        var campusIds = await ResolveCampusesAsync(request.CampusIds, cancellationToken);
        var version = await versions.GetAsync(userId) ?? throw new UnauthorizedAccessException();
        var schoolPublicId = await context.Schools.Where(s => s.Id == schoolId).Select(s => s.PublicId).SingleAsync(cancellationToken);

        var secret = ApiTokenSecret.Create(schoolPublicId);
        var expiresAt = now.AddDays(request.ExpiresInDays);
        var token = new ApiToken(
            schoolId, userId, request.Name, secret.Prefix, secret.SecretHash, version, request.Scopes, campusIds, expiresAt);

        context.ApiTokens.Add(token);
        await context.SaveChangesAsync(cancellationToken);
        await audit.WriteAsync(
            SecurityAuditEventType.McpTokenCreated, SecurityAuditOutcome.Success, targetType: nameof(ApiToken), targetId: token.PublicId.ToString());

        return new CreatedApiTokenDto(token.PublicId, secret.Token, expiresAt);
    }

    private async Task EnsureBelowLimitsAsync(string userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var live = context.ApiTokens.Where(t => t.RevokedAt == null && t.ExpiresAt > now);
        if (await live.CountAsync(t => t.UserId == userId, cancellationToken) >= ApiToken.MaxLivePerAccount
            || await live.CountAsync(cancellationToken) >= ApiToken.MaxLivePerSchool)
        {
            throw Refused(nameof(CreateApiTokenCommand.Name), ValidationMessages.ApiTokenLimit);
        }
    }

    private async Task<List<int>> ResolveCampusesAsync(IReadOnlyList<Guid> publicIds, CancellationToken cancellationToken)
    {
        // null means every campus: the school's administrators.
        var allowed = await campusAccess.GetAllowedCampusIdsAsync(cancellationToken);
        var campusIds = new List<int>();
        foreach (var publicId in publicIds.Distinct())
        {
            var campusId = await context.Campuses.ResolveIdAsync(publicId, cancellationToken);
            if (allowed is not null && !allowed.Contains(campusId))
            {
                throw new ForbiddenAccessException();
            }

            campusIds.Add(campusId);
        }

        return campusIds;
    }

    private static ValidationException Refused(string property, string message) => new([new ValidationFailure(property, message)]);
}
