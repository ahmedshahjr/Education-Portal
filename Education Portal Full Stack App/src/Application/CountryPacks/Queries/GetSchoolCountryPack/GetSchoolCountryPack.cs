using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.CountryPacks.Common;

namespace EducationPortal.Application.CountryPacks.Queries.GetSchoolCountryPack;

/// <summary>
/// Reads the country pack the current school is bound to (EDP-27). Any signed-in user of the school may read it; the
/// school comes from the host, never from the request.
/// </summary>
[Authorize]
public record GetSchoolCountryPackQuery;

public class GetSchoolCountryPackQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetSchoolCountryPackQueryHandler(IApplicationDbContext context, ICurrentTenant tenant)
    {
        _context = context;
        _tenant = tenant;
    }

    /// <summary>The bound pack, or null when the school is not bound to one yet.</summary>
    public async Task<SchoolCountryPackDto?> Handle(GetSchoolCountryPackQuery request, CancellationToken cancellationToken)
    {
        var schoolId = _tenant.SchoolId;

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

        return await _context.CountryPacks
            .AsNoTracking()
            .Where(p => p.Code == code && p.Version == version)
            .Select(p => new SchoolCountryPackDto(p.Code, p.Name, p.Version))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
