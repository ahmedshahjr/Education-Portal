using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Sync.Commands.ResolveSyncConflict;

/// <summary>
/// Closes an open dual-payment conflict of a campus (EDP-22) with a resolution and the accountant's reason. A conflict is
/// resolved once; a second attempt is refused. No receipt, journal entry or balance changes: both receipts and the credit to
/// <c>2150 Advance fee credit</c> stay as they were. A conflict on another school is not found; another campus of the same
/// school is refused with 403. Needs the OfflineSync module with the Approve right on the conflict's campus. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.OfflineSync, Right = AccessRight.Approve)]
public record ResolveSyncConflictCommand
{
    /// <summary>The conflict's public id. The route names it; an id in the body is ignored.</summary>
    public Guid ConflictId { get; init; }

    public ConflictResolution Resolution { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class ResolveSyncConflictCommandValidator : AbstractValidator<ResolveSyncConflictCommand>
{
    public ResolveSyncConflictCommandValidator()
    {
        RuleFor(c => c.ConflictId).NotEqual(Guid.Empty).WithMessage(_ => ValidationMessages.SyncIdRequired);
        RuleFor(c => c.Resolution).IsInEnum();
        RuleFor(c => c.Reason.Trim())
            .NotEmpty()
            .MaximumLength(DualPaymentConflict.ResolutionReasonMaxLength);
    }
}

public class ResolveSyncConflictCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;
    private readonly TimeProvider _clock;

    public ResolveSyncConflictCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog, TimeProvider clock)
    {
        _context = context;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
        _clock = clock;
    }

    public async Task Handle(ResolveSyncConflictCommand request, CancellationToken cancellationToken)
    {
        var conflictId = await _context.DualPaymentConflicts.ResolveIdAsync(request.ConflictId, cancellationToken);
        var conflict = await _context.DualPaymentConflicts.SingleAsync(c => c.Id == conflictId, cancellationToken);

        await _campusAccess.EnsureCampusAsync(conflict.CampusId, ModuleCode.OfflineSync, AccessRight.Approve, cancellationToken);

        if (conflict.IsResolved)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.ConflictId), ValidationMessages.SyncConflictAlreadyResolved)]);
        }

        conflict.Resolve(request.Resolution, request.Reason, _clock.GetUtcNow());
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.SyncConflictResolved,
            SecurityAuditOutcome.Success,
            targetType: nameof(DualPaymentConflict),
            targetId: conflict.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
