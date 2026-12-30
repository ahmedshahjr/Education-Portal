using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.CountryPacks.Common;

/// <summary>Turns the pack code of a request into the stored code, or refuses an unknown pack.</summary>
public static class CountryPackLookup
{
    public static async Task<string> RequireCodeAsync(IApplicationDbContext context, string code, CancellationToken cancellationToken)
    {
        var upper = code.ToUpperInvariant();
        return await context.CountryPacks.AnyAsync(p => p.Code == upper, cancellationToken)
            ? upper
            : throw new NotFoundException(nameof(CountryPack), code);
    }
}
