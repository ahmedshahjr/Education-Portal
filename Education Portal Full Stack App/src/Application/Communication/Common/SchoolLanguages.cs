using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Common;

/// <summary>The language each school's messages are written in: its country's default language, or none (English) without a country.</summary>
public static class SchoolLanguages
{
    public static async Task<Dictionary<int, string?>> ForSchoolsAsync(IApplicationDbContext context, IReadOnlyCollection<int> schoolIds, CancellationToken cancellationToken)
    {
        var schools = await context.Schools.AsNoTracking()
            .Where(s => schoolIds.Contains(s.Id))
            .Select(s => new { s.Id, s.CountryId })
            .ToListAsync(cancellationToken);
        var countryIds = schools.Where(s => s.CountryId is not null).Select(s => s.CountryId!.Value).Distinct().ToList();
        var countryLanguages = await context.Countries.AsNoTracking()
            .Where(c => countryIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.DefaultLanguage, cancellationToken);

        return schools.ToDictionary(
            s => s.Id,
            s => s.CountryId is { } country && countryLanguages.TryGetValue(country, out var language) ? language : null);
    }
}
