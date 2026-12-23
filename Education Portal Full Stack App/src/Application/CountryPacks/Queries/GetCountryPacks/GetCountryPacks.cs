using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.CountryPacks.Common;
using EducationPortal.Domain.Constants;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.CountryPacks.Queries.GetCountryPacks;

/// <summary>
/// The Phase 1 country packs (EDP-26), read-only in the master portal. Master tenant administrators only (SEC-AUTHZ-07).
/// </summary>
[Authorize(Roles = Roles.Administrator, MasterTenant = true)]
public record GetCountryPacksQuery;

public class GetCountryPacksQueryHandler(IApplicationDbContext context)
{
    public async Task<IReadOnlyList<CountryPackDto>> Handle(GetCountryPacksQuery request, CancellationToken cancellationToken) =>
        await context.CountryPacks
            .OrderBy(p => p.Code)
            .ThenBy(p => p.Version)
            .Select(p => new CountryPackDto(
                p.Code,
                p.Name,
                p.Version,
                p.IsActive,
                context.Schools.Count(s => s.CountryPackCode == p.Code && s.CountryPackVersion == p.Version)))
            .ToListAsync(cancellationToken);
}
