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

namespace EducationPortal.Application.Inventory.Commands.ReturnAssetCustody;

/// <summary>
/// Takes an issued asset back (EDP-68): closes the open custody period and records the inspection. A unit that needs a repair goes
/// to maintenance, otherwise it becomes available. Needs the Inventory module and the Edit right on the asset's campus. Audited.
/// </summary>
[Authorize(Module = ModuleCode.Inventory, Right = AccessRight.Edit)]
public record ReturnAssetCustodyCommand
{
    /// <summary>The asset's public id.</summary>
    public Guid UnitId { get; init; }

    /// <summary>The condition found at the return inspection. Optional, up to 200 characters.</summary>
    public string? ReturnCondition { get; init; }

    /// <summary>True when the inspection finds a repair is needed.</summary>
    public bool NeedsRepair { get; init; }
}

public class ReturnAssetCustodyCommandValidator : AbstractValidator<ReturnAssetCustodyCommand>
{
    public ReturnAssetCustodyCommandValidator()
    {
        RuleFor(c => c.UnitId).NotEmpty();
        RuleFor(c => c.ReturnCondition)
            .MaximumLength(AssetCustodyLog.ConditionMaxLength)
            .WithMessage(_ => ValidationMessages.InventoryFieldInvalid)
            .When(c => c.ReturnCondition is not null);
    }
}

public class ReturnAssetCustodyCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;
    private readonly TimeProvider _timeProvider;

    public ReturnAssetCustodyCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
        _timeProvider = timeProvider;
    }

    public async Task Handle(ReturnAssetCustodyCommand request, CancellationToken cancellationToken)
    {
        var unitId = await _context.InventoryUnits.ResolveIdAsync(request.UnitId, cancellationToken);
        var unit = await _context.InventoryUnits.FirstAsync(u => u.Id == unitId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(unit.CampusId, ModuleCode.Inventory, AccessRight.Edit, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, unit.CampusId, DataLockSection.InventoryCustody, DataLockRules.Today(_timeProvider), cancellationToken);

        if (unit.Status != InventoryStatus.Issued)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.UnitId), ValidationMessages.InventoryNotIssued)]);
        }

        var period = await _context.AssetCustodyLogs.FirstAsync(l => l.InventoryUnitId == unit.Id && l.ReturnedOn == null, cancellationToken);
        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

        period.Close(today, request.ReturnCondition);
        unit.Return(request.NeedsRepair);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.InventoryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(InventoryUnit),
            targetId: unit.Id.ToString(CultureInfo.InvariantCulture));
    }
}
