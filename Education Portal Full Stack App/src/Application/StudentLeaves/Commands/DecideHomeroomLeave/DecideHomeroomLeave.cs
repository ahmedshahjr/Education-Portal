using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.StudentLeaves.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.StudentLeaves.Commands.DecideHomeroomLeave;

/// <summary>
/// A homeroom teacher approves or rejects a pending leave request of a student on the roster of their own homeroom section (EDP-63).
/// Anyone else is refused, administrators included. The attendance data lock for student leaves applies, and the decision is audited.
/// Needs the Attendance module and the Edit right.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.Edit)]
public record DecideHomeroomLeaveCommand
{
    /// <summary>The leave request's public id.</summary>
    public Guid LeaveId { get; init; }

    public bool Approve { get; init; }

    public string? Remarks { get; init; }
}

public class DecideHomeroomLeaveCommandValidator : AbstractValidator<DecideHomeroomLeaveCommand>
{
    public DecideHomeroomLeaveCommandValidator()
    {
        RuleFor(c => c.LeaveId).NotEmpty();
        RuleFor(c => c.Remarks).MaximumLength(StudentLeaveRequest.DecisionRemarksMaxLength);
    }
}

public class DecideHomeroomLeaveCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly ISecurityAuditLog _auditLog;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public DecideHomeroomLeaveCommandHandler(
        IApplicationDbContext context,
        IIdentityService identityService,
        ISecurityAuditLog auditLog,
        IUser user,
        TimeProvider clock)
    {
        _context = context;
        _identityService = identityService;
        _auditLog = auditLog;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(DecideHomeroomLeaveCommand request, CancellationToken cancellationToken)
    {
        var teacherId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty)
            ?? throw new ForbiddenAccessException();
        var leaveId = await _context.StudentLeaveRequests.ResolveIdAsync(request.LeaveId, cancellationToken);
        var leave = await _context.StudentLeaveRequests.SingleAsync(l => l.Id == leaveId, cancellationToken);

        var isOnMyRoster = await HomeroomLeaveAccess.HomeroomStudentIds(_context, teacherId)
            .AnyAsync(studentId => studentId == leave.StudentUserDetailsId, cancellationToken);
        if (!isOnMyRoster)
        {
            throw new ForbiddenAccessException();
        }

        await DataLockRules.EnsureOpenAsync(_context, _clock, leave.CampusId, DataLockSection.AttendanceStudentLeaves, DataLockRules.Today(_clock), cancellationToken);
        await StudentLeaveDecisionWriter.RecordAsync(_context, _auditLog, _clock, leave, teacherId, request.Approve, request.Remarks, cancellationToken);
    }
}
