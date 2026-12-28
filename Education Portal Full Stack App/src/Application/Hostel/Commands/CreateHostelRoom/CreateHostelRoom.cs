using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Hostel.Commands.CreateHostelRoom;

/// <summary>
/// Adds a room to a hostel building. The campus is the building's campus, and the Create right is checked on it. Room numbers
/// are unique per building and the bed capacity is at least one. Needs the Hostel module.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.Create)]
public record CreateHostelRoomCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid BuildingId { get; init; }

    public string RoomNumber { get; init; } = string.Empty;

    public int BedCapacity { get; init; }

    /// <summary>What each boarder in the room is billed per month. Null means the room is not billed.</summary>
    public decimal? MonthlyRate { get; init; }
}

public class CreateHostelRoomCommandValidator : AbstractValidator<CreateHostelRoomCommand>
{
    public CreateHostelRoomCommandValidator()
    {
        RuleFor(r => r.BuildingId).NotEmpty();
        HostelRules.RoomFields(this, r => r.RoomNumber, r => r.BedCapacity, r => r.MonthlyRate);
    }
}

public class CreateHostelRoomCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public CreateHostelRoomCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(CreateHostelRoomCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var building = await _context.HostelBuildings.FirstOrDefaultAsync(b => b.SchoolId == schoolId && b.PublicId == request.BuildingId, cancellationToken);
        Guard.Against.NotFound(request.BuildingId, building);
        await _campusAccess.EnsureCampusAsync(building.CampusId, ModuleCode.Hostel, AccessRight.Create, cancellationToken);

        await HostelRules.EnsureRoomNumberFreeAsync(_context, building.Id, request.RoomNumber, cancellationToken);

        var room = HostelRoom.Create(schoolId, building.CampusId, building.Id, request.RoomNumber, request.BedCapacity, request.MonthlyRate);
        _context.HostelRooms.Add(room);
        await _context.SaveChangesAsync(cancellationToken);

        return room.PublicId;
    }
}
