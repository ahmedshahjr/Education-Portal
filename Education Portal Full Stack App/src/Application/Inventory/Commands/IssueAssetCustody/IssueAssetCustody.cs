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

namespace EducationPortal.Application.Inventory.Commands.IssueAssetCustody;

/// <summary>
/// Hands an available asset to one staff member (EDP-68) and opens their custody period. A unit has one holder at a time. While the
/// period is open the holder's exit clearance cannot pass the Inventory department. Needs the Inventory module and the Edit right
/// on the asset's campus. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.Inventory, Right = AccessRight.Edit)]
public record IssueAssetCustodyCommand
{
    /// <summary>The asset's public id.</summary>
    public Guid UnitId { get; init; }

    /// <summary>The staff member's public id (user details).</summary>
    public Guid HolderId { get; init; }

    /// <summary>The condition at handover, for example "Good, charger included". Required, up to 200 characters.</summary>
    public string IssueCondition { get; init; } = string.Empty;
}

public class IssueAssetCustodyCommandValidator : AbstractValidator<IssueAssetCustodyCommand>
{
    public IssueAssetCustodyCommandValidator()
    {
        RuleFor(c => c.UnitId).NotEmpty();
        RuleFor(c => c.HolderId).NotEmpty();
        RuleFor(c => c.IssueCondition)
            .NotEmpty()
            .MaximumLength(AssetCustodyLog.ConditionMaxLength)
            .WithMessage(_ => ValidationMessages.InventoryFieldInvalid);
    }
}

public class IssueAssetCustodyCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;
    private readonly TimeProvider _timeProvider;

    public IssueAssetCustodyCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
        _timeProvider = timeProvider;
    }

    public async Task Handle(IssueAssetCustodyCommand request, CancellationToken cancellationToken)
    {
        var unitId = await _context.InventoryUnits.ResolveIdAsync(request.UnitId, cancellationToken);
        var unit = await _context.InventoryUnits.FirstAsync(u => u.Id == unitId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(unit.CampusId, ModuleCode.Inventory, AccessRight.Edit, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, unit.CampusId, DataLockSection.InventoryCustody, DataLockRules.Today(_timeProvider), cancellationToken);

        if (unit.Status != InventoryStatus.Available)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.UnitId), ValidationMessages.InventoryNotAvailable)]);
        }

        var holderId = await _context.UserDetails.Where(u => u.SchoolId == unit.SchoolId).ResolveIdAsync(request.HolderId, cancellationToken);

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        unit.Issue(holderId);
        _context.AssetCustodyLogs.Add(AssetCustodyLog.Open(unit.SchoolId, unit.CampusId, unit.Id, holderId, today, request.IssueCondition));
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another request issued the asset first: the unique index on the open custody period refuses the second one.
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.UnitId), ValidationMessages.InventoryNotAvailable)]);
        }

        await _auditLog.WriteAsync(
            SecurityAuditEventType.InventoryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(InventoryUnit),
            targetId: unit.Id.ToString(CultureInfo.InvariantCulture));
    }
}
