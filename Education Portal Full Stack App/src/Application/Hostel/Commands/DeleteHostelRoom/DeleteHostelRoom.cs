using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Ardalis.GuardClauses;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Commands.DeleteHostelRoom;

/// <summary>
/// Deletes a hostel room. Refused while the room has any bed allocation, current or past, so the boarding history is never lost.
/// The Delete right is checked on the room's campus. Needs the Hostel module.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.Delete)]
public record DeleteHostelRoomCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid RoomId { get; init; }
}

public class DeleteHostelRoomCommandValidator : AbstractValidator<DeleteHostelRoomCommand>
{
    public DeleteHostelRoomCommandValidator()
    {
        RuleFor(r => r.RoomId).NotEmpty();
    }
}

public class DeleteHostelRoomCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public DeleteHostelRoomCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task Handle(DeleteHostelRoomCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var room = await _context.HostelRooms.FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RoomId, cancellationToken);
        Guard.Against.NotFound(request.RoomId, room);
        await _campusAccess.EnsureCampusAsync(room.CampusId, ModuleCode.Hostel, AccessRight.Delete, cancellationToken);

        var hasBeds = await _context.HostelBedAllocations.AnyAsync(a => a.RoomId == room.Id, cancellationToken);
        if (hasBeds)
        {
            throw HostelRules.Invalid("RoomId", ValidationMessages.HostelRoomHasBoarders);
        }

        _context.HostelRooms.Remove(room);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
