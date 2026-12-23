using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;

/// <summary>
/// Sets or advances the cutoff of one section on one campus (EDP-6). A cutoff is never in the future. Moving it backward
/// reopens closed days, so it needs a reason. Needs the Period data locks module and the Edit right on the campus. Audited.
/// </summary>
[Authorize(Module = ModuleCode.DataLocks, Right = AccessRight.Edit)]
public record SetPeriodCutoffCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus's public id. Locks are campus-scoped.</summary>
    public Guid CampusId { get; init; }

    public DataLockSection Section { get; init; }

    /// <summary>The last closed day. Not after today.</summary>
    public DateOnly CutoffDate { get; init; }

    /// <summary>Why the cutoff changed. Required when it moves backward; at most 500 characters.</summary>
    public string? Reason { get; init; }
}

public class SetPeriodCutoffCommandValidator : AbstractValidator<SetPeriodCutoffCommand>
{
    public SetPeriodCutoffCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Section).IsInEnum();
        RuleFor(c => c.Reason).MaximumLength(PeriodLock.ReasonMaxLength);
    }
}

public class SetPeriodCutoffCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public SetPeriodCutoffCommandHandler(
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

    public async Task Handle(SetPeriodCutoffCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.DataLocks, AccessRight.Edit, cancellationToken);

        // The cutoff is a day of the campus's own calendar, so "today" is taken in its country's time zone (EDP-6).
        var timeZoneId = await _context.Schools.AsNoTracking()
            .Where(s => s.Id == schoolId)
            .Join(_context.Countries.AsNoTracking(), s => s.CountryId, c => c.Id, (s, c) => c.TimeZoneId)
            .SingleOrDefaultAsync(cancellationToken);
        var today = DataLockRules.TodayIn(_clock, timeZoneId);
        if (request.CutoffDate > today)
        {
            throw CalendarRules.Invalid("CutoffDate", ValidationMessages.DataLockCutoffInFuture);
        }

        var periodLock = await PeriodLockStore.GetOrStartAsync(_context, schoolId, campusId, request.Section, cancellationToken);
        var previous = periodLock.CutoffDate;
        if (previous == request.CutoffDate)
        {
            return;
        }

        var movesBackward = previous is { } before && request.CutoffDate < before;
        if (movesBackward && string.IsNullOrWhiteSpace(request.Reason))
        {
            throw CalendarRules.Invalid("Reason", ValidationMessages.DataLockReasonRequired);
        }

        var now = _clock.GetUtcNow();
        periodLock.SetCutoff(request.CutoffDate, today);
        PeriodLockStore.Record(_context, periodLock, PeriodLockChangeKind.CutoffChanged, previous, request.CutoffDate, request.Reason?.Trim(), null, _user.Id, now);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.PeriodLockChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(PeriodLock),
            targetId: periodLock.Id.ToString(CultureInfo.InvariantCulture));
    }
}
