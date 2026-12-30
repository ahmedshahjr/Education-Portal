using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Commands.CreateApiToken;

/// <summary>
/// Makes an access token for the signed-in account (ADR-029). The token acts as that account and nothing more, so no one can
/// hand out rights they do not have. Refused on the master tenant: there is no platform-wide token. Needs Users &amp; Roles
/// with the Create right.
/// </summary>
[Authorize(Module = ModuleCode.UsersRoles, Right = AccessRight.Create)]
public record CreateApiTokenCommand
{
    public string Name { get; init; } = string.Empty;

    public int ExpiresInDays { get; init; }

    /// <summary>Also allow draft tools. Reading is always allowed.</summary>
    public bool AllowDraftWrites { get; init; }

    /// <summary>Limit the token to these campuses. Empty means every campus the account may see.</summary>
    public IReadOnlyList<Guid> CampusIds { get; init; } = [];
}

public class CreateApiTokenCommandValidator : AbstractValidator<CreateApiTokenCommand>
{
    public const int MaxCampuses = 100;

    public CreateApiTokenCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(ApiToken.NameMaxLength);
        RuleFor(c => c.ExpiresInDays).InclusiveBetween(1, ApiToken.MaxLifetimeDays);
        RuleFor(c => c.CampusIds).NotNull();
        RuleFor(c => c.CampusIds.Count).LessThanOrEqualTo(MaxCampuses).When(c => c.CampusIds is not null);
        RuleForEach(c => c.CampusIds).NotEmpty();
    }
}

public class CreateApiTokenCommandHandler(
    IApplicationDbContext context,
    ICurrentTenant tenant,
    IUser user,
    ICampusAccess campusAccess,
    IAccountSecurityStamps stamps,
    ISecurityAuditLog audit,
    TimeProvider timeProvider)
{
    public async Task<CreatedApiTokenDto> Handle(CreateApiTokenCommand request, CancellationToken cancellationToken)
    {
        if (tenant.IsMaster)
        {
            throw new ForbiddenAccessException();
        }

        var userId = user.Id ?? throw new UnauthorizedAccessException();
        var schoolId = tenant.SchoolId;

        // null means every campus: the school's administrators.
        var allowed = await campusAccess.GetAllowedCampusIdsAsync(cancellationToken);
        var campusIds = new List<int>();
        foreach (var publicId in request.CampusIds.Distinct())
        {
            var campusId = await context.Campuses.ResolveIdAsync(publicId, cancellationToken);
            if (allowed is not null && !allowed.Contains(campusId))
            {
                throw new ForbiddenAccessException();
            }

            campusIds.Add(campusId);
        }

        var stampHash = await stamps.GetHashAsync(userId) ?? throw new UnauthorizedAccessException();
        var schoolPublicId = await context.Schools.Where(s => s.Id == schoolId).Select(s => s.PublicId).SingleAsync(cancellationToken);
        var secret = ApiTokenSecret.Create(schoolPublicId);
        var expiresAt = timeProvider.GetUtcNow().AddDays(request.ExpiresInDays);
        var token = new ApiToken(
            schoolId, userId, request.Name, secret.Prefix, secret.SecretHash, stampHash, request.AllowDraftWrites, campusIds, expiresAt);

        context.ApiTokens.Add(token);
        await context.SaveChangesAsync(cancellationToken);
        await audit.WriteAsync(
            SecurityAuditEventType.McpTokenCreated, SecurityAuditOutcome.Success, targetType: nameof(ApiToken), targetId: token.PublicId.ToString());

        return new CreatedApiTokenDto(token.PublicId, secret.Token, expiresAt);
    }
}
