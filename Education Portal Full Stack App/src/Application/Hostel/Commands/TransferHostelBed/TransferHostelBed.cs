using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Ardalis.GuardClauses;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Commands.TransferHostelBed;

/// <summary>
/// Moves a student to another bed. The open bed closes on the transfer day and a new one opens in the target room, in one
/// transaction, so the history is kept. The target room needs a free bed and the student must be eligible there (active and
/// enrolled at its campus). Needs the Hostel module and the Edit right on both campuses.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.Edit)]
public record TransferHostelBedCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The student's person public id.</summary>
    public Guid StudentId { get; init; }

    public Guid ToRoomId { get; init; }

    /// <summary>The day of the transfer. Not before the day the student got the current bed.</summary>
    public DateOnly TransferDate { get; init; }
}

public class TransferHostelBedCommandValidator : AbstractValidator<TransferHostelBedCommand>
{
    public TransferHostelBedCommandValidator()
    {
        RuleFor(c => c.StudentId).NotEmpty();
        RuleFor(c => c.ToRoomId).NotEmpty();
        RuleFor(c => c.TransferDate).NotEqual(default(DateOnly));
    }
}

public class TransferHostelBedCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public TransferHostelBedCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(TransferHostelBedCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var profile = await _context.StudentProfiles
            .FirstOrDefaultAsync(s => s.SchoolId == schoolId && s.UserDetails.PublicId == request.StudentId, cancellationToken)
            ?? throw new NotFoundException(request.StudentId.ToString(), nameof(StudentProfile));

        var current = await _context.HostelBedAllocations
            .FirstOrDefaultAsync(a => a.SchoolId == schoolId && a.StudentUserDetailsId == profile.UserDetailsId && a.EndedOn == null, cancellationToken);
        Guard.Against.NotFound(request.StudentId, current);

        var from = await _context.HostelRooms.FirstAsync(r => r.Id == current.RoomId, cancellationToken);
        var target = await _context.HostelRooms.FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.ToRoomId, cancellationToken);
        Guard.Against.NotFound(request.ToRoomId, target);

        await _campusAccess.EnsureCampusAsync(from.CampusId, ModuleCode.Hostel, AccessRight.Edit, cancellationToken);
        await _campusAccess.EnsureCampusAsync(target.CampusId, ModuleCode.Hostel, AccessRight.Edit, cancellationToken);

        if (target.Id == from.Id)
        {
            throw HostelRules.Invalid("ToRoomId", EducationPortal.Application.Common.Localization.ValidationMessages.HostelBedTransferSameRoom);
        }

        if (request.TransferDate < current.StartedOn)
        {
            throw HostelRules.Invalid("TransferDate", EducationPortal.Application.Common.Localization.ValidationMessages.HostelBedDateBeforeStart);
        }

        await HostelBeds.EnsureEligibleAsync(_context, profile, target.CampusId, cancellationToken);
        var targetBuilding = await _context.HostelBuildings.FirstAsync(b => b.Id == target.BuildingId, cancellationToken);
        HostelBeds.EnsureGenderAllowed(profile, targetBuilding.GenderPolicy);

        return await _context.ExecuteInTransactionAsync(async ct =>
        {
            // Close the old bed first, so the open-bed index never sees two open beds for the student.
            current.End(request.TransferDate, HostelBedEndReason.Transferred);
            await _context.SaveChangesAsync(ct);

            await HostelBeds.EnsureFreeBedAsync(_context, target, ct);

            var allocation = HostelBedAllocation.Start(schoolId, target.CampusId, target.Id, profile.UserDetailsId, request.TransferDate);
            _context.HostelBedAllocations.Add(allocation);
            await _context.SaveChangesAsync(ct);
            return allocation.PublicId;
        }, cancellationToken);
    }
}
