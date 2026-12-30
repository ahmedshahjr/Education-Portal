using EducationPortal.Application.Campuses.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Mcp.Common;

/// <summary>Narrows the owner's campuses to the token's campuses on a request made with a token (ADR-029).</summary>
public sealed class TokenCampusAccess(CampusAccess inner, IMcpCaller caller) : ICampusAccess
{
    public async Task<IReadOnlyCollection<int>?> GetAllowedCampusIdsAsync(CancellationToken cancellationToken) =>
        Narrow(await inner.GetAllowedCampusIdsAsync(cancellationToken));

    public async Task<IReadOnlyCollection<int>?> GetAllowedCampusIdsAsync(
        ModuleCode module, AccessRight right, CancellationToken cancellationToken) =>
        Narrow(await inner.GetAllowedCampusIdsAsync(module, right, cancellationToken));

    public async Task EnsureCampusAsync(int campusId, CancellationToken cancellationToken) =>
        Ensure(campusId, await GetAllowedCampusIdsAsync(cancellationToken));

    public async Task EnsureCampusAsync(int campusId, ModuleCode module, AccessRight right, CancellationToken cancellationToken) =>
        Ensure(campusId, await GetAllowedCampusIdsAsync(module, right, cancellationToken));

    private IReadOnlyCollection<int>? Narrow(IReadOnlyCollection<int>? owner)
    {
        if (caller.Token is not { CampusIds.Count: > 0 } token)
        {
            return owner;
        }

        return owner is null ? token.CampusIds : [.. owner.Intersect(token.CampusIds)];
    }

    private static void Ensure(int campusId, IReadOnlyCollection<int>? allowed)
    {
        if (allowed is not null && !allowed.Contains(campusId))
        {
            throw new ForbiddenAccessException();
        }
    }
}
