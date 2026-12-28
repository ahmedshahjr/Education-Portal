using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Parents.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Parents.Queries.GetMyChildLeaveRequests;

/// <summary>The leave requests sent for one linked child, newest first (EDP-65). Read only. Needs the Parent communication module and the View right.</summary>
[Authorize(Module = ModuleCode.ParentCommunication, Right = AccessRight.View)]
public record GetMyChildLeaveRequestsQuery
{
    public Guid StudentId { get; init; }
}

/// <summary>One leave request for a linked child. The decision fields stay empty while it is pending or cancelled.</summary>
public record MyChildLeaveRequestDto(
    Guid Id,
    DateOnly StartDate,
    DateOnly EndDate,
    string Reason,
    LeaveStatus Status,
    DateTimeOffset? DecidedAt,
    string? DecisionRemarks);

public class GetMyChildLeaveRequestsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;

    public GetMyChildLeaveRequestsQueryHandler(IApplicationDbContext context, IIdentityService identityService, IUser user)
    {
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task<IReadOnlyList<MyChildLeaveRequestDto>> Handle(GetMyChildLeaveRequestsQuery request, CancellationToken cancellationToken)
    {
        var parentId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var studentId = await _context.UserDetails.ResolveIdAsync(request.StudentId, cancellationToken);
        await ParentChildren.RequireAcademicLinkAsync(_context, parentId, studentId, cancellationToken);

        return await _context.StudentLeaveRequests
            .AsNoTracking()
            .Where(r => r.StudentUserDetailsId == studentId)
            .OrderByDescending(r => r.StartDate)
            .ThenByDescending(r => r.Id)
            .Select(r => new MyChildLeaveRequestDto(r.PublicId, r.StartDate, r.EndDate, r.Reason, r.Status, r.DecidedAt, r.DecisionRemarks))
            .ToListAsync(cancellationToken);
    }
}
