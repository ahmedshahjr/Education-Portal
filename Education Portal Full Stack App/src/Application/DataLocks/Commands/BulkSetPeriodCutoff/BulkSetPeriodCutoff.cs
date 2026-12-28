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

namespace EducationPortal.Application.DataLocks.Commands.BulkSetPeriodCutoff;

/// <summary>
/// Sets the cutoff of every section of one module group on one campus to the same date (EDP-6), such as the month-end
/// close of all fees and accounting sections. The same rules as a single cutoff apply to each section: not in the future,
/// and a backward move needs a reason. If any section would refuse, nothing changes. Needs the Period data locks module and
/// the Edit right on the campus. Each changed section is audited.
/// </summary>
[Authorize(Module = ModuleCode.DataLocks, Right = AccessRight.Edit)]
public record BulkSetPeriodCutoffCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus's public id. Locks are campus-scoped.</summary>
    public Guid CampusId { get; init; }

    /// <summary>The module group whose sections are locked.</summary>
    public DataLockGroup Group { get; init; }

    /// <summary>The last closed day, for every section of the group. Not after today.</summary>
    public DateOnly CutoffDate { get; init; }

    /// <summary>Why the cutoffs changed. Required when a section moves backward; at most 500 characters.</summary>
    public string? Reason { get; init; }
}

public class BulkSetPeriodCutoffCommandValidator : AbstractValidator<BulkSetPeriodCutoffCommand>
{
    public BulkSetPeriodCutoffCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Group).IsInEnum();
        RuleFor(c => c.Reason).MaximumLength(PeriodLock.ReasonMaxLength);
    }
}

public class BulkSetPeriodCutoffCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public BulkSetPeriodCutoffCommandHandler(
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

    /// <summary>Returns how many sections changed. A section already at that date is left as it is.</summary>
    public async Task<int> Handle(BulkSetPeriodCutoffCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.DataLocks, AccessRight.Edit, cancellationToken);

        var today = await PeriodCutoffRules.EnsureNotInFutureAsync(_context, _clock, schoolId, request.CutoffDate, cancellationToken);

        // Check every section before changing any, so a refused section leaves the whole group as it was.
        var changes = new List<(PeriodLock Lock, DateOnly? Previous)>();
        foreach (var section in DataLockGroups.SectionsOf(request.Group))
        {
            var periodLock = await PeriodLockStore.GetOrStartAsync(_context, schoolId, campusId, section, cancellationToken);
            var previous = periodLock.CutoffDate;
            if (previous == request.CutoffDate)
            {
                continue;
            }

            var movesBackward = previous is { } before && request.CutoffDate < before;
            if (movesBackward && string.IsNullOrWhiteSpace(request.Reason))
            {
                throw CalendarRules.Invalid("Reason", ValidationMessages.DataLockReasonRequired);
            }

            changes.Add((periodLock, previous));
        }

        if (changes.Count == 0)
        {
            return 0;
        }

        var now = _clock.GetUtcNow();
        var reason = request.Reason?.Trim();
        foreach (var (periodLock, previous) in changes)
        {
            periodLock.SetCutoff(request.CutoffDate, today);
            PeriodLockStore.Record(_context, periodLock, PeriodLockChangeKind.CutoffChanged, previous, request.CutoffDate, reason, null, _user.Id, now);
        }

        await _context.SaveChangesAsync(cancellationToken);

        foreach (var (periodLock, _) in changes)
        {
            await _auditLog.WriteAsync(
                SecurityAuditEventType.PeriodLockChanged,
                SecurityAuditOutcome.Success,
                targetType: nameof(PeriodLock),
                targetId: periodLock.Id.ToString(CultureInfo.InvariantCulture));
        }

        return changes.Count;
    }
}
