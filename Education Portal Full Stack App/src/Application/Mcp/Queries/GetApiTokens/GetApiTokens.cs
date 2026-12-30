using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Mcp.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Queries.GetApiTokens;

/// <summary>
/// The school's access tokens, newest first: a school administrator sees all of them, anyone else their own. Never returns a
/// secret or its hash.
/// </summary>
[Authorize]
public record GetApiTokensQuery;

public class GetApiTokensQueryHandler(IApplicationDbContext context, IUser user, IApiTokenOwnerRule ownerRule, IIdentityService identityService, TimeProvider timeProvider)
{
    /// <summary>Old revoked and expired tokens drop off the end of the list.</summary>
    public const int MaxListed = 200;

    public async Task<IReadOnlyList<ApiTokenDto>> Handle(GetApiTokensQuery request, CancellationToken cancellationToken)
    {
        var userId = await ownerRule.EnsureStaffAsync(cancellationToken);
        var tokens = context.ApiTokens.AsNoTracking();
        if (!(user.Roles?.Contains(Roles.Administrator) ?? false))
        {
            tokens = tokens.Where(t => t.UserId == userId);
        }

        var rows = await tokens.OrderByDescending(t => t.Id).Take(MaxListed).ToListAsync(cancellationToken);
        var campusIds = rows.SelectMany(t => t.CampusIds).Distinct().ToList();
        var campuses = await context.Campuses.AsNoTracking()
            .Where(c => campusIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.PublicId, cancellationToken);

        var owners = new Dictionary<string, string>();
        foreach (var ownerId in rows.Select(t => t.UserId).Distinct())
        {
            owners[ownerId] = await identityService.GetUserNameAsync(ownerId) ?? string.Empty;
        }

        var now = timeProvider.GetUtcNow();
        return rows.Select(t => new ApiTokenDto(
                t.PublicId,
                t.Name,
                t.Prefix,
                owners[t.UserId],
                t.Scopes,
                t.CampusIds.Where(campuses.ContainsKey).Select(id => campuses[id]).ToList(),
                t.Created,
                t.ExpiresAt,
                t.LastUsedAt,
                t.RevokedAt is not null ? ApiTokenState.Revoked : t.ExpiresAt <= now ? ApiTokenState.Expired : ApiTokenState.Active))
            .ToList();
    }
}
