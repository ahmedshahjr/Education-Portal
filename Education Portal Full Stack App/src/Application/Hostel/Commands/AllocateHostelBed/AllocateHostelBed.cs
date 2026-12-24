using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Ardalis.GuardClauses;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Commands.AllocateHostelBed;

/// <summary>
/// Gives a student a bed in a room. The student must be active and enrolled at the room's campus, the room must have a free bed
/// and the student may hold only one open bed. The Create right is checked on the room's campus. Needs the Hostel module.
/// The student's gender must match a single-gender building's policy.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.Create)]
public record AllocateHostelBedCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid RoomId { get; init; }

    /// <summary>The student's person public id.</summary>
    public Guid StudentId { get; init; }

    /// <summary>The day the bed is given.</summary>
    public DateOnly StartDate { get; init; }
}

public class AllocateHostelBedCommandValidator : AbstractValidator<AllocateHostelBedCommand>
{
    public AllocateHostelBedCommandValidator()
    {
        RuleFor(c => c.RoomId).NotEmpty();
        RuleFor(c => c.StudentId).NotEmpty();
        RuleFor(c => c.StartDate).NotEqual(default(DateOnly)).WithName("StartDate");
    }
}

public class AllocateHostelBedCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public AllocateHostelBedCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(AllocateHostelBedCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var room = await _context.HostelRooms.FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RoomId, cancellationToken);
        Guard.Against.NotFound(request.RoomId, room);
        await _campusAccess.EnsureCampusAsync(room.CampusId, ModuleCode.Hostel, AccessRight.Create, cancellationToken);

        var profile = await _context.StudentProfiles
            .FirstOrDefaultAsync(s => s.SchoolId == schoolId && s.UserDetails.PublicId == request.StudentId, cancellationToken)
            ?? throw new NotFoundException(request.StudentId.ToString(), nameof(StudentProfile));
        await HostelBeds.EnsureEligibleAsync(_context, profile, room.CampusId, cancellationToken);
        var building = await _context.HostelBuildings.FirstAsync(b => b.Id == room.BuildingId, cancellationToken);
        HostelBeds.EnsureGenderAllowed(profile, building.GenderPolicy);

        return await _context.ExecuteInTransactionAsync(async ct =>
        {
            var alreadyBoarding = await _context.HostelBedAllocations.AnyAsync(a => a.StudentUserDetailsId == profile.UserDetailsId && a.EndedOn == null, ct);
            if (alreadyBoarding)
            {
                throw HostelRules.Invalid("StudentId", ValidationMessages.HostelStudentAlreadyBoarding);
            }

            await HostelBeds.EnsureFreeBedAsync(_context, room, ct);

            var allocation = HostelBedAllocation.Start(schoolId, room.CampusId, room.Id, profile.UserDetailsId, request.StartDate);
            _context.HostelBedAllocations.Add(allocation);
            await _context.SaveChangesAsync(ct);
            return allocation.PublicId;
        }, cancellationToken);
    }
}
