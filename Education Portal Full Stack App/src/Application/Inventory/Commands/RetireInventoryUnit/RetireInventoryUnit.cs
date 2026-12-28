using System.Globalization;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Inventory.Commands.RetireInventoryUnit;

/// <summary>
/// Retires an asset for good, for disposal or write-off (EDP-20). A retired asset is kept for the record and cannot be issued
/// again. An issued asset must be taken back first. Needs the Inventory module and the Approve right on the asset's campus. Audited.
/// </summary>
[Authorize(Module = ModuleCode.Inventory, Right = AccessRight.Approve)]
public record RetireInventoryUnitCommand
{
    /// <summary>The asset's public id. The route names it; an id in the body is ignored.</summary>
    public Guid UnitId { get; init; }

    /// <summary>Why the asset is disposed of. Required.</summary>
    public string Reason { get; init; } = string.Empty;
}

public class RetireInventoryUnitCommandValidator : AbstractValidator<RetireInventoryUnitCommand>
{
    public RetireInventoryUnitCommandValidator()
    {
        RuleFor(c => c.UnitId).NotEmpty();
        RuleFor(c => c.Reason)
            .NotEmpty()
            .MaximumLength(InventoryUnit.RetirementReasonMaxLength)
            .WithMessage(_ => ValidationMessages.InventoryFieldInvalid);
    }
}

public class RetireInventoryUnitCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;

    private readonly TimeProvider _timeProvider;

    public RetireInventoryUnitCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog, TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        _context = context;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
    }

    public async Task Handle(RetireInventoryUnitCommand request, CancellationToken cancellationToken)
    {
        var unitId = await _context.InventoryUnits.ResolveIdAsync(request.UnitId, cancellationToken);
        var unit = await _context.InventoryUnits.FirstAsync(u => u.Id == unitId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(unit.CampusId, ModuleCode.Inventory, AccessRight.Approve, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, unit.CampusId, DataLockSection.InventoryCustody, DataLockRules.Today(_timeProvider), cancellationToken);

        if (unit.Status == InventoryStatus.Issued)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.UnitId), ValidationMessages.InventoryRetireIssued)]);
        }

        unit.Retire(request.Reason);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.InventoryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(InventoryUnit),
            targetId: unit.Id.ToString(CultureInfo.InvariantCulture));
    }
}
