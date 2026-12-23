using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentLeaves.Commands.DecideStudentLeave;

/// <summary>
/// A staff member approves or rejects a pending student leave request (EDP-65). A decided request cannot be decided again. The
/// decision is recorded with the staff member and the time. Needs the Approve right on the Parent communication module and the
/// campus of the request.
/// </summary>
[Authorize(Module = ModuleCode.ParentCommunication, Right = AccessRight.Approve)]
public record DecideStudentLeaveCommand
{
    /// <summary>The leave request's public id.</summary>
    public Guid LeaveId { get; init; }

    public bool Approve { get; init; }

    public string? Remarks { get; init; }
}

public class DecideStudentLeaveCommandValidator : AbstractValidator<DecideStudentLeaveCommand>
{
    public DecideStudentLeaveCommandValidator()
    {
        RuleFor(c => c.LeaveId).NotEmpty();
        RuleFor(c => c.Remarks).MaximumLength(StudentLeaveRequest.DecisionRemarksMaxLength);
    }
}

public class DecideStudentLeaveCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly ISecurityAuditLog _auditLog;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public DecideStudentLeaveCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        ISecurityAuditLog auditLog,
        IUser user,
        TimeProvider clock)
    {
        _clock = clock;
        _auditLog = auditLog;
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
    }

    public async Task Handle(DecideStudentLeaveCommand request, CancellationToken cancellationToken)
    {
        var deciderId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var leaveId = await _context.StudentLeaveRequests.ResolveIdAsync(request.LeaveId, cancellationToken);
        var leave = await _context.StudentLeaveRequests.SingleAsync(l => l.Id == leaveId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(leave.CampusId, ModuleCode.ParentCommunication, AccessRight.Approve, cancellationToken);

        var decidedAt = _clock.GetUtcNow();
        if (request.Approve)
        {
            leave.Approve(deciderId, decidedAt, request.Remarks);
        }
        else
        {
            leave.Reject(deciderId, decidedAt, request.Remarks);
        }

        await _context.SaveChangesAsync(cancellationToken);
        await _auditLog.WriteAsync(
            SecurityAuditEventType.LeaveDecided,
            SecurityAuditOutcome.Success,
            targetType: nameof(StudentLeaveRequest),
            targetId: leave.PublicId.ToString());
    }
}
