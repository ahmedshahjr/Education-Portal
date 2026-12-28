using System.Globalization;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Inventory.Commands.WriteOffIssuedInventoryUnit;

/// <summary>
/// Writes off an asset that is still held by a staff member, because it was lost or damaged beyond repair (EDP-68). The custody
/// period is closed today with the reason, the asset is taken back and retired in the same save, so the asset cannot be issued
/// again and the holder no longer blocks the HR exit gate. Needs the Inventory module and the Approve right on the asset's campus,
/// and the reason is mandatory. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.Inventory, Right = AccessRight.Approve)]
public record WriteOffIssuedInventoryUnitCommand
{
    /// <summary>The asset's public id. The route names it; an id in the body is ignored.</summary>
    public Guid UnitId { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public class WriteOffIssuedInventoryUnitCommandValidator : AbstractValidator<WriteOffIssuedInventoryUnitCommand>
{
    /// <summary>The reason is stored in the custody period's condition with this prefix, so it must leave room for it.</summary>
    public const string ReasonPrefix = "Written off: ";

    public WriteOffIssuedInventoryUnitCommandValidator()
    {
        RuleFor(c => c.UnitId).NotEmpty();
        RuleFor(c => c.Reason)
            .NotEmpty()
            .MaximumLength(AssetCustodyLog.ConditionMaxLength - ReasonPrefix.Length)
            .WithMessage(_ => ValidationMessages.InventoryFieldInvalid);
    }
}

public class WriteOffIssuedInventoryUnitCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;
    private readonly TimeProvider _timeProvider;

    public WriteOffIssuedInventoryUnitCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
        _timeProvider = timeProvider;
    }

    public async Task Handle(WriteOffIssuedInventoryUnitCommand request, CancellationToken cancellationToken)
    {
        var unitId = await _context.InventoryUnits.ResolveIdAsync(request.UnitId, cancellationToken);
        var unit = await _context.InventoryUnits.FirstAsync(u => u.Id == unitId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(unit.CampusId, ModuleCode.Inventory, AccessRight.Approve, cancellationToken);
        var today = DataLockRules.Today(_timeProvider);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, unit.CampusId, DataLockSection.InventoryCustody, today, cancellationToken);

        if (unit.Status != InventoryStatus.Issued)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new FluentValidation.Results.ValidationFailure(nameof(request.UnitId), ValidationMessages.InventoryNotIssued)]);
        }

        var period = await _context.AssetCustodyLogs.FirstAsync(l => l.InventoryUnitId == unit.Id && l.ReturnedOn == null, cancellationToken);
        period.Close(today, WriteOffIssuedInventoryUnitCommandValidator.ReasonPrefix + request.Reason.Trim());
        unit.Return(needsRepair: false);
        unit.Retire(request.Reason);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.InventoryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(InventoryUnit),
            targetId: unit.Id.ToString(CultureInfo.InvariantCulture));
    }
}
