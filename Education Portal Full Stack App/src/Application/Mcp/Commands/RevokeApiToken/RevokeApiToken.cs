using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Commands.RevokeApiToken;

/// <summary>
/// Ends an access token at once (ADR-029). Its owner or a school administrator may do it. Another school's token is a 404.
/// </summary>
[Authorize]
public record RevokeApiTokenCommand(Guid Id);

public class RevokeApiTokenCommandHandler(IApplicationDbContext context, IUser user, IApiTokenOwnerRule ownerRule, ISecurityAuditLog audit, TimeProvider timeProvider)
{
    public async Task Handle(RevokeApiTokenCommand request, CancellationToken cancellationToken)
    {
        var userId = await ownerRule.EnsureStaffAsync(cancellationToken);
        var token = await context.ApiTokens.FirstOrDefaultAsync(t => t.PublicId == request.Id, cancellationToken)
            ?? throw new NotFoundException(request.Id.ToString(), nameof(ApiToken));

        if (token.UserId != userId && !(user.Roles?.Contains(Roles.Administrator) ?? false))
        {
            throw new ForbiddenAccessException();
        }

        if (token.RevokedAt is not null)
        {
            return;
        }

        token.Revoke(timeProvider.GetUtcNow());
        await context.SaveChangesAsync(cancellationToken);
        await audit.WriteAsync(
            SecurityAuditEventType.McpTokenRevoked, SecurityAuditOutcome.Success, targetType: nameof(ApiToken), targetId: token.PublicId.ToString());
    }
}
