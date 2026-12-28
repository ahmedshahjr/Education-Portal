using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Inventory.Queries.GetInventoryUnits;

/// <summary>
/// The serialized assets of the school on the campuses the user may view, with the current holder of each issued one (EDP-68).
/// Optional campus and status filters. Needs the Inventory module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Inventory, Right = AccessRight.View)]
public record GetInventoryUnitsQuery
{
    /// <summary>Only the assets of this campus (campus public id). Refused when the user may not view it.</summary>
    public Guid? CampusId { get; init; }

    /// <summary>Only the assets in this status.</summary>
    public InventoryStatus? Status { get; init; }
}

/// <summary>One serialized asset. The holder is set only while the asset is issued.</summary>
public sealed record InventoryUnitDto(
    Guid Id,
    Guid CampusId,
    string SerialNumber,
    string Name,
    string Category,
    InventoryStatus Status,
    Guid? HolderId,
    string? HolderName,
    decimal? PurchaseCost,
    DateOnly? PurchasedOn,
    DateOnly? WarrantyExpiresOn,
    string? RetirementReason);

public class GetInventoryUnitsQueryValidator : AbstractValidator<GetInventoryUnitsQuery>
{
    public GetInventoryUnitsQueryValidator()
    {
        RuleFor(q => q.CampusId).NotEqual(Guid.Empty).When(q => q.CampusId is not null);
        RuleFor(q => q.Status).IsInEnum().When(q => q.Status is not null);
    }
}

public class GetInventoryUnitsQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetInventoryUnitsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<InventoryUnitDto>> Handle(GetInventoryUnitsQuery request, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Inventory, AccessRight.View, cancellationToken);

        int? requestedCampusId = null;
        if (request.CampusId is { } campusPublicId)
        {
            var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Inventory, AccessRight.View, cancellationToken);
            requestedCampusId = campusId;
        }

        var rows = await (
            from unit in _context.InventoryUnits.AsNoTracking()
            join campus in _context.Campuses.AsNoTracking() on unit.CampusId equals campus.Id
            join holder in _context.UserDetails.AsNoTracking() on unit.CurrentHolderUserDetailsId equals holder.Id into holders
            from holder in holders.DefaultIfEmpty()
            where allowed == null || allowed.Contains(unit.CampusId)
            where requestedCampusId == null || unit.CampusId == requestedCampusId
            where request.Status == null || unit.Status == request.Status
            orderby unit.SerialNumber
            select new
            {
                unit.PublicId,
                CampusId = campus.PublicId,
                unit.SerialNumber,
                unit.Name,
                unit.Category,
                unit.Status,
                HolderId = holder == null ? (Guid?)null : holder.PublicId,
                HolderName = holder == null ? null : holder.FirstName + " " + holder.LastName,
                unit.PurchaseCost,
                unit.PurchasedOn,
                unit.WarrantyExpiresOn,
                unit.RetirementReason,
            }).ToListAsync(cancellationToken);

        return rows.Select(r => new InventoryUnitDto(r.PublicId, r.CampusId, r.SerialNumber, r.Name, r.Category, r.Status, r.HolderId, r.HolderName, r.PurchaseCost, r.PurchasedOn, r.WarrantyExpiresOn, r.RetirementReason)).ToList();
    }
}
