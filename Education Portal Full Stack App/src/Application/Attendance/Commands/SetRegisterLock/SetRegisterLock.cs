using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using System.Globalization;

namespace EducationPortal.Application.Attendance.Commands.SetRegisterLock;

/// <summary>
/// Locks or unlocks a saved daily register (EDP-34). A locked register rejects every save by a teacher until a principal unlocks it.
/// Needs the Attendance module and the Approve right, on the register's campus.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.Approve)]
public record SetAttendanceRegisterLockCommand
{
    public Guid RegisterId { get; init; }

    public bool Locked { get; init; }

    /// <summary>Why the register is unlocked. Required when unlocking and kept in the lock history; ignored when locking.</summary>
    public string? Reason { get; init; }
}

public class SetAttendanceRegisterLockCommandValidator : AbstractValidator<SetAttendanceRegisterLockCommand>
{
    public SetAttendanceRegisterLockCommandValidator()
    {
        RuleFor(c => c.RegisterId).NotEmpty();
        When(c => !c.Locked, () =>
        {
            RuleFor(c => c.Reason)
                .NotEmpty().WithMessage(_ => ValidationMessages.DataLockReasonRequired)
                .MaximumLength(AttendanceRegisterLockChange.ReasonMaxLength);
        });
    }
}

public class SetAttendanceRegisterLockCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly ISecurityAuditLog _auditLog;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public SetAttendanceRegisterLockCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        ISecurityAuditLog auditLog,
        IUser user,
        TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _auditLog = auditLog;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(SetAttendanceRegisterLockCommand request, CancellationToken cancellationToken)
    {
        var registerId = await _context.AttendanceRegisters.ResolveIdAsync(request.RegisterId, cancellationToken);
        var register = await _context.AttendanceRegisters.SingleAsync(r => r.Id == registerId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(register.CampusId, ModuleCode.Attendance, AccessRight.Approve, cancellationToken);

        var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
        var now = _clock.GetUtcNow();
        if (request.Locked)
        {
            register.Lock(personId, now);
            _context.AttendanceRegisterLockChanges.Add(AttendanceRegisterLockChange.RecordLock(register.SchoolId, register.CampusId, register.Id, personId, now));
        }
        else
        {
            register.Unlock();
            _context.AttendanceRegisterLockChanges.Add(AttendanceRegisterLockChange.RecordUnlock(register.SchoolId, register.CampusId, register.Id, request.Reason, personId, now));
        }

        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.AttendanceRegisterLockChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(AttendanceRegister),
            targetId: register.Id.ToString(CultureInfo.InvariantCulture));
    }
}
