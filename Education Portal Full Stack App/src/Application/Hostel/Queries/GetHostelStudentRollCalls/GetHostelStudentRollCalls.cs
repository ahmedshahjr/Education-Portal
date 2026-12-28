using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Hostel.Queries.GetHostelStudentRollCalls;

/// <summary>One night of a boarder's roll call history.</summary>
public sealed record HostelStudentRollCallDto(DateOnly Date, string RoomNumber, bool Present);

/// <summary>
/// A boarder's past roll call marks, newest first (EDP-72), from the campuses the user may view. Needs the Hostel module and the
/// View right.
/// </summary>
[Authorize(Module = ModuleCode.Hostel, Right = AccessRight.View)]
public record GetHostelStudentRollCallsQuery
{
    /// <summary>The most nights returned, about one term.</summary>
    public const int MaxNights = 90;

    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The student's public id.</summary>
    public Guid StudentId { get; init; }
}

public class GetHostelStudentRollCallsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public GetHostelStudentRollCallsQueryHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _context = context;
        _tenant = tenant;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<HostelStudentRollCallDto>> Handle(GetHostelStudentRollCallsQuery request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var studentId = await _context.UserDetails.Where(u => u.SchoolId == schoolId).ResolveIdAsync(request.StudentId, cancellationToken);
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Hostel, AccessRight.View, cancellationToken);

        return await (
            from entry in _context.HostelRollCallEntries.AsNoTracking()
            join room in _context.HostelRooms.AsNoTracking() on entry.RoomId equals room.Id
            where entry.SchoolId == schoolId && entry.StudentUserDetailsId == studentId
            where allowed == null || allowed.Contains(entry.CampusId)
            orderby entry.RollCallDate descending
            select new HostelStudentRollCallDto(entry.RollCallDate, room.RoomNumber, entry.Present))
            .Take(GetHostelStudentRollCallsQuery.MaxNights)
            .ToListAsync(cancellationToken);
    }
}
