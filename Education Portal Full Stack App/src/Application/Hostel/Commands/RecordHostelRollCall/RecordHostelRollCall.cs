using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Ardalis.GuardClauses;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Commands.RecordHostelRollCall;

/// <summary>One boarder's mark in a roll call: the bed's public id and whether the boarder is present.</summary>
public sealed record RollCallMark(Guid AllocationId, bool Present);

/// <summary>
/// Records the nightly roll call of a hostel room for today (EDP-72, EDP-89). Each open bed of the room is marked once a day. Needs the
/// Hostel module and the Create right on the room's campus; the roll call of a room on a campus the user may not see is refused.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.Create)]
public record RecordHostelRollCallCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The room's public id.</summary>
    public Guid RoomId { get; init; }

    /// <summary>One mark per boarder. A bed may appear once.</summary>
    public IReadOnlyList<RollCallMark> Marks { get; init; } = [];
}

public class RecordHostelRollCallCommandValidator : AbstractValidator<RecordHostelRollCallCommand>
{
    public RecordHostelRollCallCommandValidator()
    {
        RuleFor(c => c.RoomId).NotEmpty();
        RuleFor(c => c.Marks).NotEmpty();
        RuleFor(c => c.Marks).Must(m => m.Select(x => x.AllocationId).Distinct().Count() == m.Count)
            .WithMessage(_ => ValidationMessages.RollCallMarkedOnce);
        RuleForEach(c => c.Marks).ChildRules(m => m.RuleFor(x => x.AllocationId).NotEmpty());
    }
}

public class RecordHostelRollCallCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _time;

    public RecordHostelRollCallCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider time)
    {
        _campusAccess = campusAccess;
        _context = context;
        _tenant = tenant;
        _time = time;
    }

    public async Task<int> Handle(RecordHostelRollCallCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var room = await _context.HostelRooms.AsNoTracking()
            .FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.PublicId == request.RoomId, cancellationToken);
        Guard.Against.NotFound(request.RoomId, room);
        await _campusAccess.EnsureCampusAsync(room.CampusId, ModuleCode.Hostel, AccessRight.Create, cancellationToken);

        // Only the open beds of this room can be marked: an ended or foreign bed is not found.
        var beds = await _context.HostelBedAllocations.AsNoTracking()
            .Where(a => a.SchoolId == schoolId && a.RoomId == room.Id && a.EndedOn == null)
            .ToDictionaryAsync(a => a.PublicId, cancellationToken);

        var today = DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
        var bedIds = new List<int>();
        foreach (var mark in request.Marks)
        {
            beds.TryGetValue(mark.AllocationId, out var bed);
            Guard.Against.NotFound(mark.AllocationId, bed);
            bedIds.Add(bed.Id);
        }

        var alreadyRecorded = await _context.HostelRollCallEntries.AsNoTracking()
            .AnyAsync(e => e.SchoolId == schoolId && e.RollCallDate == today && bedIds.Contains(e.AllocationId), cancellationToken);
        if (alreadyRecorded)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Marks), ValidationMessages.RollCallAlreadyRecorded)]);
        }

        var now = _time.GetUtcNow();
        foreach (var mark in request.Marks)
        {
            var bed = beds[mark.AllocationId];
            _context.HostelRollCallEntries.Add(HostelRollCallEntry.Create(schoolId, room.CampusId, room.Id, bed.Id, bed.StudentUserDetailsId, today, mark.Present, now));
        }

        await _context.SaveChangesAsync(cancellationToken);
        return request.Marks.Count;
    }
}
