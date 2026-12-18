using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;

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
}

public class SetAttendanceRegisterLockCommandValidator : AbstractValidator<SetAttendanceRegisterLockCommand>
{
    public SetAttendanceRegisterLockCommandValidator()
    {
        RuleFor(c => c.RegisterId).NotEmpty();
    }
}

public class SetAttendanceRegisterLockCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public SetAttendanceRegisterLockCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        IIdentityService identityService,
        IUser user,
        TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
        _clock = clock;
    }

    public async Task Handle(SetAttendanceRegisterLockCommand request, CancellationToken cancellationToken)
    {
        var registerId = await _context.AttendanceRegisters.ResolveIdAsync(request.RegisterId, cancellationToken);
        var register = await _context.AttendanceRegisters.SingleAsync(r => r.Id == registerId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(register.CampusId, ModuleCode.Attendance, AccessRight.Approve, cancellationToken);

        if (request.Locked)
        {
            var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty);
            register.Lock(personId, _clock.GetUtcNow());
        }
        else
        {
            register.Unlock();
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
