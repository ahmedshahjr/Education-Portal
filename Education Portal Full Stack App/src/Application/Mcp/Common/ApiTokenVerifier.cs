using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Mcp.Common;

public sealed record ApiTokenVerification(ApiToken? Token, bool Accepted);

/// <summary>
/// Finds a presented token among the current school's tokens and checks its secret, its life and its owner's token version.
/// A wrong secret finds nothing, so a guess learns nothing about a prefix.
/// </summary>
public interface IApiTokenVerifier
{
    Task<ApiTokenVerification> VerifyAsync(string prefix, string secret, CancellationToken cancellationToken);
}

public sealed class ApiTokenVerifier(IApplicationDbContext context, IApiTokenVersions versions, TimeProvider timeProvider)
    : IApiTokenVerifier
{
    /// <summary>The last use is saved at most this often, so a busy client does not write on every call.</summary>
    private static readonly TimeSpan LastUsedPrecision = TimeSpan.FromMinutes(1);

    public async Task<ApiTokenVerification> VerifyAsync(string prefix, string secret, CancellationToken cancellationToken)
    {
        var token = await context.ApiTokens.FirstOrDefaultAsync(t => t.Prefix == prefix, cancellationToken);
        if (token is null || !ApiTokenSecret.Matches(secret, token.SecretHash))
        {
            return new ApiTokenVerification(null, false);
        }

        var now = timeProvider.GetUtcNow();
        if (!token.IsActive(now) || await versions.GetAsync(token.UserId) != token.OwnerTokenVersion)
        {
            return new ApiTokenVerification(token, false);
        }

        if (token.LastUsedAt is null || now - token.LastUsedAt >= LastUsedPrecision)
        {
            token.MarkUsed(now);
            await context.SaveChangesAsync(cancellationToken);
        }

        return new ApiTokenVerification(token, true);
    }
}
