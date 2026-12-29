using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Common;

/// <summary>
/// The guard a gated duty (transport, hostel, security) calls before it assigns a person (EDP-53). The duty passes only when
/// the person holds a verified clearance of the type that has not expired. The transport and hostel duties call it.
/// </summary>
public static class StaffClearanceRules
{
    /// <summary>Checks every clearance that the country pack bound to the school requires. A school without a pack requires none.</summary>
    public static async Task EnsureRequiredForSchoolAsync(
        IApplicationDbContext context,
        TimeProvider clock,
        int schoolId,
        int staffId,
        CancellationToken cancellationToken)
    {
        var packCode = await context.Schools
            .AsNoTracking()
            .Where(s => s.Id == schoolId)
            .Select(s => s.CountryPackCode)
            .SingleAsync(cancellationToken);

        if (packCode is not null)
        {
            await EnsureRequiredForPackAsync(context, clock, staffId, packCode, cancellationToken);
        }
    }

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
