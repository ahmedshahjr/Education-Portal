using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.Entities;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Common;

/// <summary>
/// The currency and its minor-unit decimals of a school, read from its country (EDP-39). Fees never hard-code a currency:
/// a school without a country cannot set fees.
/// </summary>
public static class SchoolCurrency
{
    public static async Task<Country> LoadAsync(IApplicationDbContext context, int schoolId, CancellationToken cancellationToken)
    {
        var countryId = await context.Schools
            .AsNoTracking()
            .Where(s => s.Id == schoolId)
            .Select(s => s.CountryId)
            .SingleAsync(cancellationToken);

        var country = countryId is null
            ? null
            : await context.Countries.AsNoTracking().SingleOrDefaultAsync(c => c.Id == countryId.Value, cancellationToken);

        return country ?? throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure("Country", ValidationMessages.FeesNeedCountry)]);
    }
}
