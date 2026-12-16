using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using System.Globalization;

namespace EducationPortal.Application.DataLocks.Commands.GrantPeriodUnlock;

/// <summary>
/// Opens a closed section of one campus for writes for a short time (EDP-6). A reason is required. The window is 24 hours
/// by default and at most 72 hours. Needs the Approve right on the Period data locks module and the campus. Audited.
/// </summary>
[Authorize(Module = ModuleCode.DataLocks, Right = AccessRight.Approve)]
public record GrantPeriodUnlockCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus's public id.</summary>
    public Guid CampusId { get; init; }

    public DataLockSection Section { get; init; }

    /// <summary>Why the section is opened. Required, at most 500 characters.</summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>How long the unlock lasts, in whole hours from 1 to 72. Leave it out for 24 hours.</summary>
    public int? DurationHours { get; init; }
}

public class GrantPeriodUnlockCommandValidator : AbstractValidator<GrantPeriodUnlockCommand>
{
    public GrantPeriodUnlockCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Section).IsInEnum();
        RuleFor(c => c.Reason).MaximumLength(PeriodLock.ReasonMaxLength);
    }
}

public class GrantPeriodUnlockCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public GrantPeriodUnlockCommandHandler(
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

    public async Task<DateTimeOffset> Handle(GrantPeriodUnlockCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw CalendarRules.Invalid("Reason", ValidationMessages.DataLockReasonRequired);
        }

        var hours = request.DurationHours ?? (int)PeriodLock.DefaultUnlockDuration.TotalHours;
        if (hours is < 1 or > 72)
        {
            throw CalendarRules.Invalid("DurationHours", ValidationMessages.DataLockDurationInvalid);
        }

        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.DataLocks, AccessRight.Approve, cancellationToken);

        var periodLock = await PeriodLockStore.GetOrStartAsync(_context, schoolId, campusId, request.Section, cancellationToken);
        var now = _clock.GetUtcNow();
        var reason = request.Reason.Trim();
        periodLock.GrantTemporaryUnlock(reason, TimeSpan.FromHours(hours), now);

        var expiresAt = periodLock.UnlockedUntil!.Value;
        PeriodLockStore.Record(_context, periodLock, PeriodLockChangeKind.TemporaryUnlockGranted, periodLock.CutoffDate, periodLock.CutoffDate, reason, expiresAt, _user.Id, now);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.PeriodLockChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(PeriodLock),
            targetId: periodLock.Id.ToString(CultureInfo.InvariantCulture));

        return expiresAt;
    }
}
