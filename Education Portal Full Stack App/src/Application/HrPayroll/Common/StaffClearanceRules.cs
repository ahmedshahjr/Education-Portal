using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>
/// The guard a gated duty (transport, hostel, security) calls before it assigns a person (EDP-53). The duty passes only when
/// the person holds a verified clearance of the type that has not expired. No duty calls it yet: the duties come with their
/// own modules.
/// </summary>
public static class StaffClearanceRules
{
    /// <summary>
    /// Checks every clearance the country pack requires (see <see cref="CountryPackClearanceRequirements"/>). A pack that
    /// requires none passes at once. The first missing clearance is refused.
    /// </summary>
    public static async Task EnsureRequiredForPackAsync(
        IApplicationDbContext context,
        TimeProvider clock,
        int staffId,
        string packCode,
        CancellationToken cancellationToken)
    {
        foreach (var type in CountryPackClearanceRequirements.For(packCode))
        {
            await EnsureClearedAsync(context, clock, staffId, type, cancellationToken);
        }
    }

    public static async Task EnsureClearedAsync(
        IApplicationDbContext context,
        TimeProvider clock,
        int staffId,
        ClearanceType type,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var cleared = await context.StaffClearances
            .AsNoTracking()
            .AnyAsync(c => c.UserDetailsId == staffId && c.Type == type && c.Status == ClearanceStatus.Verified && c.ExpiryDate > today, cancellationToken);

        if (!cleared)
        {
            throw new ClearanceRequiredException(type);
        }
    }
}
