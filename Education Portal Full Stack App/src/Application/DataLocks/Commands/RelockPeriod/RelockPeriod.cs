using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace EducationPortal.Application.DataLocks.Commands.RelockPeriod;

/// <summary>
/// Ends an active temporary unlock before it expires (EDP-6). Returns <c>false</c> when none is active. Needs the Approve
/// right on the Period data locks module and the campus. Audited.
/// </summary>
[Authorize(Module = ModuleCode.DataLocks, Right = AccessRight.Approve)]
public record RelockPeriodCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus's public id.</summary>
    public Guid CampusId { get; init; }

    public DataLockSection Section { get; init; }
}

public class RelockPeriodCommandValidator : AbstractValidator<RelockPeriodCommand>
{
    public RelockPeriodCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Section).IsInEnum();
    }
}

public class RelockPeriodCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public RelockPeriodCommandHandler(
        IApplicationDbContext context,
        ISecurityAuditLog auditLog,
        ICurrentTenant tenant,
        ICampusAccess campusAccess,
        IUser user,
        TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
        _user = user;
        _clock = clock;
    }

    public async Task<bool> Handle(RelockPeriodCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.DataLocks, AccessRight.Approve, cancellationToken);

        var periodLock = await _context.PeriodLocks
            .SingleOrDefaultAsync(l => l.CampusId == campusId && l.Section == request.Section, cancellationToken);
        if (periodLock is null)
        {
            return false;
        }

        var now = _clock.GetUtcNow();
        if (!periodLock.Relock(now))
        {
            return false;
        }

        PeriodLockStore.Record(_context, periodLock, PeriodLockChangeKind.ManuallyRelocked, periodLock.CutoffDate, periodLock.CutoffDate, null, null, _user.Id, now);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.PeriodLockChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(PeriodLock),
            targetId: periodLock.Id.ToString(CultureInfo.InvariantCulture));
        return true;
    }
}
