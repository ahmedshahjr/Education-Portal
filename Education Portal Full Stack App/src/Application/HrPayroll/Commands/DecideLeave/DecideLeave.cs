using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Timetable.Substitutes;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.HrPayroll.Commands.DecideLeave;

/// <summary>
/// The Principal approves or rejects a pending leave application once (EDP-57). A decided application cannot be decided
/// again. Needs the Approve right on HR and payroll and the campus of the leave.
/// </summary>
[Authorize(Module = ModuleCode.HrPayroll, Right = AccessRight.Approve)]
public record DecideLeaveCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The leave application's public id.</summary>
    public Guid LeaveId { get; init; }

    public bool Approve { get; init; }

    public string? Remarks { get; init; }
}

public class DecideLeaveCommandValidator : AbstractValidator<DecideLeaveCommand>
{
    public DecideLeaveCommandValidator()
    {
        RuleFor(c => c.LeaveId).NotEmpty();
        RuleFor(c => c.Remarks).MaximumLength(LeaveApplication.DecisionRemarksMaxLength);
    }
}

public class DecideLeaveCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;
    private readonly ISecurityAuditLog _auditLog;
    private readonly TimeProvider _clock;
    private readonly IUser _user;
    private readonly IIdentityService _identity;

    public DecideLeaveCommandHandler(IApplicationDbContext context, ICurrentTenant tenant, ICampusAccess campusAccess, ISecurityAuditLog auditLog, TimeProvider clock, IUser user, IIdentityService identity)
    {
        _auditLog = auditLog;
        _campusAccess = campusAccess;
        _clock = clock;
        _context = context;
        _identity = identity;
        _tenant = tenant;
        _user = user;
    }

    public async Task Handle(DecideLeaveCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var leaveId = await _context.LeaveApplications.Where(l => l.SchoolId == schoolId).ResolveIdAsync(request.LeaveId, cancellationToken);
        var leave = await _context.LeaveApplications.FirstAsync(l => l.Id == leaveId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(leave.CampusId, ModuleCode.HrPayroll, AccessRight.Approve, cancellationToken);

        // A decided leave is final: refuse it with a message the form can show, not a server error.
        if (leave.Status != LeaveStatus.Pending)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(LeaveApplication.Status), ValidationMessages.LeaveDecisionNotPending)]);
        }

        // No one decides their own leave, whatever rights they hold (EDP-57).
        if (await _identity.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty) == leave.UserDetailsId)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(LeaveApplication.Status), ValidationMessages.LeaveSelfDecision)]);
        }

        await DataLockRules.EnsureOpenRangeAsync(_context, _clock, leave.CampusId, DataLockSection.HrStaffAttendanceAndLeaves, leave.StartDate, leave.EndDate, cancellationToken);

        var decidedBy = _user.Id ?? string.Empty;
        var decidedAt = _clock.GetUtcNow();
        if (request.Approve)
        {
            var unpaidDays = await LeaveUnpaidDays.CountAsync(_context, leave, cancellationToken);
            leave.Approve(request.Remarks, unpaidDays, decidedBy, decidedAt);

            // The approver is told when the leave leaves lessons without a substitute (EDP-60), in the same save.
            if (!string.IsNullOrEmpty(decidedBy))
            {
                var teacherName = await _context.UserDetails.AsNoTracking()
                    .Where(u => u.Id == leave.UserDetailsId)
                    .Select(u => u.FirstName + " " + u.LastName)
                    .SingleAsync(cancellationToken);
                await SubstituteAlerts.QueueUncoveredAsync(
                    _context, schoolId, leave.CampusId, leave.UserDetailsId, teacherName, leave.StartDate, leave.EndDate, decidedBy, decidedAt, cancellationToken);
            }
        }
        else
        {
            leave.Reject(request.Remarks, decidedBy, decidedAt);
        }

        await _context.SaveChangesAsync(cancellationToken);
        await _auditLog.WriteAsync(
            SecurityAuditEventType.LeaveDecided,
            SecurityAuditOutcome.Success,
            targetType: nameof(LeaveApplication),
            targetId: leave.PublicId.ToString());
    }
}
