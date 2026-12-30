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
    /// requires none passes at once.
    /// </summary>
    public static Task EnsureRequiredForPackAsync(
        IApplicationDbContext context,
        TimeProvider clock,
        int staffId,
        string packCode,
        CancellationToken cancellationToken) =>
        EnsureRequirementsAsync(context, clock, staffId, CountryPackClearanceRequirements.For(packCode), cancellationToken);

    /// <summary>
    /// Checks the requirements that bind the person's track and department. The first missing clearance is refused.
    /// </summary>
    public static async Task EnsureRequirementsAsync(
        IApplicationDbContext context,
        TimeProvider clock,
        int staffId,
        IReadOnlyList<ClearanceRequirement> requirements,
        CancellationToken cancellationToken)
    {
        if (requirements.Count == 0)
        {
            return;
        }

        var profile = await context.StaffProfiles
            .AsNoTracking()
            .Where(p => p.UserDetailsId == staffId)
            .Select(p => new { p.Track, p.Department })
            .SingleOrDefaultAsync(cancellationToken);

        foreach (var type in requirements.Where(r => r.AppliesTo(profile?.Track, profile?.Department)).Select(r => r.Type).Distinct())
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
