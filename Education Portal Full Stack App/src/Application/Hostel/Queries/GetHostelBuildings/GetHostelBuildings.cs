using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Hostel.Queries.GetHostelBuildings;

/// <summary>Lists the hostel buildings of the school's campuses, or of one campus, by name. Needs the Hostel module and the View right.</summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.View)]
public record GetHostelBuildingsQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this campus's buildings, or every campus when left out.</summary>
    public Guid? CampusId { get; init; }
}

public class GetHostelBuildingsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetHostelBuildingsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<HostelBuildingDto>> Handle(GetHostelBuildingsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await CalendarRules.ResolveOptionalCampusAsync(_context, schoolId, request.CampusId, cancellationToken);
        if (campusId is { } campusIdToCheck)
        {
            await _campusAccess.EnsureCampusAsync(campusIdToCheck, ModuleCode.Hostel, AccessRight.View, cancellationToken);
        }

        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Hostel, AccessRight.View, cancellationToken);

        var currency = await SchoolCurrency.FindAsync(_context, schoolId, cancellationToken);

        return await _context.HostelBuildings
            .AsNoTracking()
            .Where(b => b.SchoolId == schoolId && (campusId == null || b.CampusId == campusId))
            .Where(b => allowed == null || allowed.Contains(b.CampusId))
            .Join(_context.Campuses, b => b.CampusId, k => k.Id, (b, k) => new { Building = b, CampusPublicId = k.PublicId })
            .OrderBy(x => x.Building.Name)
            .Select(x => new HostelBuildingDto(x.Building.PublicId, x.CampusPublicId, x.Building.Name, x.Building.GenderPolicy, x.Building.MonthlyMessRate, currency.CurrencyCode, currency.CurrencyDecimals))
            .ToListAsync(cancellationToken);
    }
}
