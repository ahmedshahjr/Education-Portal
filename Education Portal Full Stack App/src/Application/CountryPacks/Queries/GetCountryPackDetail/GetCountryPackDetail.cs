using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Domain.Entities;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.CountryPacks.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.CountryPacks.Queries.GetCountryPackDetail;

/// <summary>One country pack and version, for the master portal's detail view (EDP-26). Master tenant administrators only.</summary>
[Authorize(Roles = Roles.Administrator, MasterTenant = true)]
public record GetCountryPackDetailQuery
{
    public string Code { get; init; } = string.Empty;

    public int Version { get; init; }
}

public class GetCountryPackDetailQueryHandler(IApplicationDbContext context)
{
    public async Task<CountryPackDetailDto> Handle(GetCountryPackDetailQuery request, CancellationToken cancellationToken)
    {
        var pack = await context.CountryPacks
            .AsNoTracking()
            .Where(p => p.Code == request.Code && p.Version == request.Version)
            .Select(p => new
            {
                p.Code,
                p.Name,
                p.Version,
                p.IsActive,
                BoundSchools = context.Schools.Count(s => s.CountryPackCode == p.Code && s.CountryPackVersion == p.Version),
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(CountryPack), $"{request.Code} v{request.Version}");

        return new CountryPackDetailDto(
            pack.Code,
            pack.Name,
            pack.Version,
            pack.IsActive,
            pack.BoundSchools,
            IdentityDocumentRules.ForCountryPack(pack.Code),
            CountryPackTerminology.ForCountryPack(pack.Code));
    }
}
