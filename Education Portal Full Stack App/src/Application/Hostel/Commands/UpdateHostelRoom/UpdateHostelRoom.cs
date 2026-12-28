using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Ardalis.GuardClauses;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Commands.UpdateHostelRoom;

/// <summary>
/// Changes a room's number or bed capacity. The capacity cannot go below the beds in use. The Edit right is checked on the
/// room's campus. Needs the Hostel module.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.Edit)]
public record UpdateHostelRoomCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid RoomId { get; init; }

    public string RoomNumber { get; init; } = string.Empty;

    public int BedCapacity { get; init; }

    /// <summary>What each boarder in the room is billed per month. Null means the room is not billed.</summary>
    public decimal? MonthlyRate { get; init; }
}

public class UpdateHostelRoomCommandValidator : AbstractValidator<UpdateHostelRoomCommand>
{
    public UpdateHostelRoomCommandValidator()
    {
        RuleFor(r => r.RoomId).NotEmpty();
        HostelRules.RoomFields(this, r => r.RoomNumber, r => r.BedCapacity, r => r.MonthlyRate);
    }
}

public class UpdateHostelRoomCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public UpdateHostelRoomCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(UpdateHostelRoomCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var room = await _context.HostelRooms.FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RoomId, cancellationToken);
        Guard.Against.NotFound(request.RoomId, room);
        await _campusAccess.EnsureCampusAsync(room.CampusId, ModuleCode.Hostel, AccessRight.Edit, cancellationToken);

        var normalized = request.RoomNumber.Trim().ToUpperInvariant();
        if (normalized != room.RoomNumber)
        {
            await HostelRules.EnsureRoomNumberFreeAsync(_context, room.BuildingId, normalized, cancellationToken);
        }

        var occupied = await _context.HostelBedAllocations.CountAsync(a => a.RoomId == room.Id && a.EndedOn == null, cancellationToken);
        if (request.BedCapacity < occupied)
        {
            throw HostelRules.Invalid("BedCapacity", ValidationMessages.HostelCapacityBelowOccupied);
        }

        room.Update(request.RoomNumber, request.BedCapacity, request.MonthlyRate);
        await _context.SaveChangesAsync(cancellationToken);
        return room.PublicId;
    }
}
