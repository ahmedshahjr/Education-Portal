using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Common;

/// <summary>Only a staff account of a school holds access tokens: not the master tenant, a student or a parent (ADR-029).</summary>
public interface IApiTokenOwnerRule
{
    /// <summary>The signed-in account's id, or a refusal.</summary>
    Task<string> EnsureStaffAsync(CancellationToken cancellationToken);
}

public sealed class ApiTokenOwnerRule(
    IApplicationDbContext context, IIdentityService identityService, IUser user, ICurrentTenant tenant) : IApiTokenOwnerRule
{
    public async Task<string> EnsureStaffAsync(CancellationToken cancellationToken)
    {
        var userId = user.Id ?? throw new UnauthorizedAccessException();
        if (tenant.IsMaster)
        {
            throw new ForbiddenAccessException();
        }

        // An account with no person is the school's own administrator.
        var personId = await identityService.FindPersonIdOfAccountAsync(userId);
        if (personId is not null && await context.UserDetails.AnyAsync(
            u => u.Id == personId && (u.UserType == UserType.Student || u.UserType == UserType.Parent), cancellationToken))
        {
            throw new ForbiddenAccessException();
        }

        return userId;
    }
}
