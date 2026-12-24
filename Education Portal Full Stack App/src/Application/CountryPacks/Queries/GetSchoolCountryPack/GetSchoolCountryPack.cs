using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.CountryPacks.Common;
using EducationPortal.Domain.ValueObjects;

namespace EducationPortal.Application.CountryPacks.Queries.GetSchoolCountryPack;

/// <summary>
/// Reads the country pack the current school is bound to (EDP-27). Any signed-in user of the school may read it; the
/// school comes from the host, never from the request. The read is cached per school (ISchoolCountryPackStore) and the
/// cache is dropped when the school's country changes.
/// </summary>
[Authorize]
public record GetSchoolCountryPackQuery;

public class GetSchoolCountryPackQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ISchoolCountryPackStore _packs;

    public GetSchoolCountryPackQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ISchoolCountryPackStore packs)
    {
        _context = context;
        _tenant = tenant;
        _packs = packs;
    }

    /// <summary>The bound pack, or null when the school is not bound to one yet.</summary>
    public Task<SchoolCountryPackDto?> Handle(GetSchoolCountryPackQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;

        return _packs.GetAsync(schoolId, ct => LoadAsync(schoolId, ct), cancellationToken);
    }

    private async Task<SchoolCountryPackDto?> LoadAsync(int schoolId, CancellationToken cancellationToken)
    {
        var binding = await _context.Schools
            .AsNoTracking()
            .Where(s => s.Id == schoolId)
            .Select(s => new { s.CountryPackCode, s.CountryPackVersion })
            .SingleAsync(cancellationToken);

        if (binding.CountryPackCode is null || binding.CountryPackVersion is null)
        {
            return null;
        }

        var code = binding.CountryPackCode;
        var version = binding.CountryPackVersion.Value;

        var pack = await _context.CountryPacks
            .AsNoTracking()
            .Where(p => p.Code == code && p.Version == version)
            .Select(p => new { p.Code, p.Name, p.Version })
            .SingleOrDefaultAsync(cancellationToken);

        return pack is null
            ? null
            : new SchoolCountryPackDto(
                pack.Code,
                pack.Name,
                pack.Version,
                IdentityDocumentRules.ForCountryPack(pack.Code),
                CountryPackTerminology.ForCountryPack(pack.Code));
    }
}
