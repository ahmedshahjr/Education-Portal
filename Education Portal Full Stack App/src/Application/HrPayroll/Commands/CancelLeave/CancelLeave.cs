using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.CancelLeave;

/// <summary>
/// Cancels an approved leave with a reason (EDP-57). Only the Principal's Approve right on the leave's campus can do it,
/// and not while the leave's days are inside a closed period of the data lock. The record stays; nothing is deleted.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Approve)]
public record CancelLeaveCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The leave application's public id.</summary>
    public Guid LeaveId { get; init; }

    /// <summary>Why the leave is cancelled. Required.</summary>
    public string Reason { get; init; } = string.Empty;
}

public class CancelLeaveCommandValidator : AbstractValidator<CancelLeaveCommand>
{
    public CancelLeaveCommandValidator()
    {
        RuleFor(c => c.LeaveId).NotEmpty();
        RuleFor(c => c.Reason).NotEmpty().MaximumLength(LeaveApplication.DecisionRemarksMaxLength);
    }
}

public class CancelLeaveCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _clock;
    private readonly ISecurityAuditLog _auditLog;
    private readonly IUser _user;

    public CancelLeaveCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider clock, ISecurityAuditLog auditLog, IUser user)
    {
        _auditLog = auditLog;
        _campusAccess = campusAccess;
        _clock = clock;
        _context = context;
        _tenant = tenant;
        _user = user;
    }

    public async Task Handle(CancelLeaveCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var leaveId = await _context.LeaveApplications.Where(l => l.SchoolId == schoolId).ResolveIdAsync(request.LeaveId, cancellationToken);
        var leave = await _context.LeaveApplications.FirstAsync(l => l.Id == leaveId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(leave.CampusId, ModuleCode.HrPayroll, AccessRight.Approve, cancellationToken);
        // A closed period always starts on the first day of the campus and runs up to its cutoff, so the start day decides for
        // every day of the leave: if it is open, every later day is open too.
        await DataLockRules.EnsureOpenAsync(_context, _clock, leave.CampusId, DataLockSection.HrStaffAttendanceAndLeaves, leave.StartDate, cancellationToken);

        leave.Cancel(request.Reason, _user.Id ?? string.Empty, _clock.GetUtcNow());
        await _context.SaveChangesAsync(cancellationToken);
        await _auditLog.WriteAsync(
            SecurityAuditEventType.LeaveDecided,
            SecurityAuditOutcome.Success,
            targetType: nameof(LeaveApplication),
            targetId: leave.PublicId.ToString());
    }
}
