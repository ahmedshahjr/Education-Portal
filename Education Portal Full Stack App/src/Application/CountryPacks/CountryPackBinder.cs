using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.CountryPacks;

/// <summary>
/// Picks the country pack a school is bound to (EDP-26): the newest active pack for the school's country code, or
/// <c>GLOBAL_DEFAULT</c> when the country has none. Fails closed when no active <c>GLOBAL_DEFAULT</c> exists.
/// </summary>
public static class CountryPackBinder
{
    public static CountryPack ForCountry(string? countryCode, IReadOnlyList<CountryPack> activePacks)
    {
        var active = activePacks.Where(p => p.IsActive).ToList();

        if (countryCode is not null)
        {
            var own = active
                .Where(p => p.Code == countryCode.Trim().ToUpperInvariant())
                .OrderByDescending(p => p.Version)
                .FirstOrDefault();

            if (own is not null)
            {
                return own;
            }
        }

        return active
            .Where(p => p.Code == CountryPack.GlobalDefaultCode)
            .OrderByDescending(p => p.Version)
            .FirstOrDefault()
            ?? throw new InvalidOperationException("No active GLOBAL_DEFAULT country pack exists, so no school can be bound.");
    }

    /// <summary>Binds the school to the pack for its country (or to <c>GLOBAL_DEFAULT</c> when it has none).</summary>
    public static async Task BindAsync(IApplicationDbContext context, School school, int? countryId, CancellationToken cancellationToken)
    {
        var countryCode = countryId is { } id
            ? await context.Countries.Where(c => c.Id == id).Select(c => c.Code).SingleAsync(cancellationToken)
            : null;

        var packs = await context.CountryPacks.Where(p => p.IsActive).ToListAsync(cancellationToken);
        var pack = ForCountry(countryCode, packs);

        school.BindCountryPack(pack.Code, pack.Version);
    }
}
