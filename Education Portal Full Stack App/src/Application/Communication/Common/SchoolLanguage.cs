using EducationPortal.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Communication.Common;

/// <summary>The default language of a school's country, which the in-app alerts are written in (ADR-005).</summary>
public static class SchoolLanguage
{
    public static async Task<string?> ForSchoolAsync(IApplicationDbContext context, int schoolId, CancellationToken cancellationToken)
    {
        var countryId = await context.Schools.AsNoTracking()
            .Where(s => s.Id == schoolId)
            .Select(s => s.CountryId)
            .SingleAsync(cancellationToken);
        if (countryId is not { } id)
        {
            return null;
        }

        return await context.Countries.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => c.DefaultLanguage)
            .SingleOrDefaultAsync(cancellationToken);
    }
}
