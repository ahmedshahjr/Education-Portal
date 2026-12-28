using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Parents.Queries.GetMyChildHostel;

/// <summary>One out-pass of the child, as the parent sees it.</summary>
public sealed record MyChildOutPassDto(DateTimeOffset OutAt, DateTimeOffset ExpectedReturnAt, DateTimeOffset? ReturnedAt, OutPassStatus Status);

/// <summary>A child's current hostel room (null without a bed) and latest out-passes, newest first.</summary>
public sealed record MyChildHostelDto(string? BuildingName, string? RoomNumber, IReadOnlyList<MyChildOutPassDto> OutPasses);

/// <summary>
/// The hostel room and out-passes of one linked child (EDP-72). The parent must be linked to the child with academic notices on;
/// any other child is refused with 403. Read only. Needs the Hostel module. No right in it is asked for, because a parent holds
/// none: the link to the child is what allows the read.
/// </summary>
[Authorize(Module = ModuleCode.Hostel)]
public record GetMyChildHostelQuery
{
    /// <summary>The most out-passes returned.</summary>
    public const int MaxOutPasses = 20;

    public Guid StudentId { get; init; }
}

public class GetMyChildHostelQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyChildHostelQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<MyChildHostelDto> Handle(GetMyChildHostelQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        await ParentChildren.RequireAcademicLinkAsync(_context, parentId, studentId, cancellationToken);

        var bed = await (
            from allocation in _context.HostelBedAllocations.AsNoTracking()
            join room in _context.HostelRooms.AsNoTracking() on allocation.RoomId equals room.Id
            join building in _context.HostelBuildings.AsNoTracking() on room.BuildingId equals building.Id
            where allocation.StudentUserDetailsId == studentId && allocation.EndedOn == null
            select new { building.Name, room.RoomNumber })
            .FirstOrDefaultAsync(cancellationToken);

        var outPasses = await _context.HostelOutPasses.AsNoTracking()
            .Where(p => p.StudentUserDetailsId == studentId)
            .OrderByDescending(p => p.OutAt)
            .Take(GetMyChildHostelQuery.MaxOutPasses)
            .Select(p => new MyChildOutPassDto(p.OutAt, p.ExpectedReturnAt, p.ReturnedAt, p.Status))
            .ToListAsync(cancellationToken);

        return new MyChildHostelDto(bed?.Name, bed?.RoomNumber, outPasses);
    }
}
