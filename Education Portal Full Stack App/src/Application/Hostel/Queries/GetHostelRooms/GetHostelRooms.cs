using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Hostel.Queries.GetHostelRooms;

/// <summary>
/// Lists the rooms of one hostel building, or of every building the user may see, by room number. Needs the Hostel module and
/// the View right. A building on a campus the user may not see is refused.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.View)]
public record GetHostelRoomsQuery
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>Only this building's rooms, or every building when left out.</summary>
    public Guid? BuildingId { get; init; }
}

public class GetHostelRoomsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetHostelRoomsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<HostelRoomDto>> Handle(GetHostelRoomsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        int? buildingId = null;
        if (request.BuildingId is { } buildingPublicId)
        {
            var building = await _context.HostelBuildings.FirstOrDefaultAsync(b => b.SchoolId == schoolId && b.PublicId == buildingPublicId, cancellationToken);
            Guard.Against.NotFound(buildingPublicId, building);
            await _campusAccess.EnsureCampusAsync(building.CampusId, ModuleCode.Hostel, AccessRight.View, cancellationToken);
            buildingId = building.Id;
        }

        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Hostel, AccessRight.View, cancellationToken);

        var currency = await SchoolCurrency.FindAsync(_context, schoolId, cancellationToken);

        return await _context.HostelRooms
            .AsNoTracking()
            .Where(r => r.SchoolId == schoolId && (buildingId == null || r.BuildingId == buildingId))
            .Where(r => allowed == null || allowed.Contains(r.CampusId))
            .Join(_context.HostelBuildings, r => r.BuildingId, b => b.Id, (r, b) => new { Room = r, BuildingPublicId = b.PublicId })
            .OrderBy(x => x.Room.RoomNumber)
            .Select(x => new HostelRoomDto(x.Room.PublicId, x.BuildingPublicId, x.Room.RoomNumber, x.Room.BedCapacity, x.Room.MonthlyRate, currency.CurrencyCode, currency.CurrencyDecimals))
            .ToListAsync(cancellationToken);
    }
}
