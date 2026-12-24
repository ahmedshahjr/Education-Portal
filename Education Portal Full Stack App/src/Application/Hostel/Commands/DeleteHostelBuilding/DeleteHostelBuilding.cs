using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Ardalis.GuardClauses;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Commands.DeleteHostelBuilding;

/// <summary>
/// Deletes a hostel building with its rooms and wardens. Refused while any room of it has a bed allocation, current or past, so
/// the boarding history is never lost. The Delete right is checked on the building's campus. Needs the Hostel module.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.Delete)]
public record DeleteHostelBuildingCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid BuildingId { get; init; }
}

public class DeleteHostelBuildingCommandValidator : AbstractValidator<DeleteHostelBuildingCommand>
{
    public DeleteHostelBuildingCommandValidator()
    {
        RuleFor(b => b.BuildingId).NotEmpty();
    }
}

public class DeleteHostelBuildingCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public DeleteHostelBuildingCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task Handle(DeleteHostelBuildingCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var building = await _context.HostelBuildings.FirstOrDefaultAsync(b => b.SchoolId == schoolId && b.PublicId == request.BuildingId, cancellationToken);
        Guard.Against.NotFound(request.BuildingId, building);
        await _campusAccess.EnsureCampusAsync(building.CampusId, ModuleCode.Hostel, AccessRight.Delete, cancellationToken);

        var rooms = await _context.HostelRooms.Where(r => r.BuildingId == building.Id).ToListAsync(cancellationToken);
        var roomIds = rooms.Select(r => r.Id).ToList();
        var hasBoarders = await _context.HostelBedAllocations.AnyAsync(a => roomIds.Contains(a.RoomId), cancellationToken);
        if (hasBoarders)
        {
            throw HostelRules.Invalid("BuildingId", ValidationMessages.HostelBuildingHasBoarders);
        }

        var wardens = await _context.HostelBuildingWardens.Where(w => w.BuildingId == building.Id).ToListAsync(cancellationToken);
        _context.HostelRooms.RemoveRange(rooms);
        _context.HostelBuildingWardens.RemoveRange(wardens);
        _context.HostelBuildings.Remove(building);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
