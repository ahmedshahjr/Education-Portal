using System.Globalization;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Inventory.Commands.RegisterInventoryUnit;

/// <summary>
/// Registers a serialized asset on a campus (EDP-68), for example a laptop with its asset tag. The serial number is unique per
/// campus. Needs the Inventory module and the Create right on the campus. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.Inventory, Right = AccessRight.Create)]
public record RegisterInventoryUnitCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The campus's public id. A campus of another school is not found.</summary>
    public Guid CampusId { get; init; }

    public string SerialNumber { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    /// <summary>What the school paid, optional. Zero or more, at most the column's limit.</summary>
    public decimal? PurchaseCost { get; init; }

    /// <summary>The purchase date, optional.</summary>
    public DateOnly? PurchasedOn { get; init; }

    /// <summary>The last day of the warranty, optional. Not before the purchase date.</summary>
    public DateOnly? WarrantyExpiresOn { get; init; }
}

public class RegisterInventoryUnitCommandValidator : AbstractValidator<RegisterInventoryUnitCommand>
{
    public RegisterInventoryUnitCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.SerialNumber)
            .NotEmpty()
            .MaximumLength(InventoryUnit.SerialNumberMaxLength)
            .WithMessage(_ => ValidationMessages.InventoryFieldInvalid);
        RuleFor(c => c.Name)
            .NotEmpty()
            .MaximumLength(InventoryUnit.NameMaxLength)
            .WithMessage(_ => ValidationMessages.InventoryFieldInvalid);
        RuleFor(c => c.Category)
            .NotEmpty()
            .MaximumLength(InventoryUnit.CategoryMaxLength)
            .WithMessage(_ => ValidationMessages.InventoryFieldInvalid);
        RuleFor(c => c.PurchaseCost)
            .InclusiveBetween(0, InventoryUnit.PurchaseCostMax)
            .When(c => c.PurchaseCost is not null)
            .WithMessage(_ => ValidationMessages.InventoryFieldInvalid);
        RuleFor(c => c.WarrantyExpiresOn)
            .GreaterThanOrEqualTo(c => c.PurchasedOn!.Value)
            .When(c => c.WarrantyExpiresOn is not null && c.PurchasedOn is not null)
            .WithMessage(_ => ValidationMessages.InventoryFieldInvalid);
    }
}

public class RegisterInventoryUnitCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;

    public RegisterInventoryUnitCommandHandler(IApplicationDbContext context, ISecurityAuditLog auditLog, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(RegisterInventoryUnitCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Inventory, AccessRight.Create, cancellationToken);

        var serial = request.SerialNumber.Trim();
        var taken = await _context.InventoryUnits.AnyAsync(u => u.CampusId == campusId && u.SerialNumber == serial, cancellationToken);
        if (taken)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.SerialNumber), ValidationMessages.InventorySerialTaken)]);
        }

        var unit = InventoryUnit.Register(schoolId, campusId, serial, request.Name, request.Category, request.PurchaseCost, request.PurchasedOn, request.WarrantyExpiresOn);
        _context.InventoryUnits.Add(unit);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.InventoryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(InventoryUnit),
            targetId: unit.Id.ToString(CultureInfo.InvariantCulture));

        return unit.PublicId;
    }
}
