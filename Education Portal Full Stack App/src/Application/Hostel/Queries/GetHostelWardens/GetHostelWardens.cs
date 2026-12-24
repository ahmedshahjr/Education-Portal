using Ardalis.GuardClauses;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Queries.GetHostelWardens;

/// <summary>
/// Lists the staff named as wardens of one hostel building, by name. Needs the Hostel module and the View right on the building's
/// campus. A building of another school is not found.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.View)]
public record GetHostelWardensQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid BuildingId { get; init; }
}

public class GetHostelWardensQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetHostelWardensQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<HostelWardenDto>> Handle(GetHostelWardensQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var building = await _context.HostelBuildings.FirstOrDefaultAsync(b => b.SchoolId == schoolId && b.PublicId == request.BuildingId, cancellationToken);
        Guard.Against.NotFound(request.BuildingId, building);
        await _campusAccess.EnsureCampusAsync(building.CampusId, ModuleCode.Hostel, AccessRight.View, cancellationToken);

        return await (
            from w in _context.HostelBuildingWardens.AsNoTracking()
            join u in _context.UserDetails.AsNoTracking() on w.UserDetailsId equals u.Id
            where w.BuildingId == building.Id
            orderby u.FirstName, u.LastName
            select new HostelWardenDto(u.PublicId, u.FirstName + " " + u.LastName))
            .ToListAsync(cancellationToken);
    }
}
