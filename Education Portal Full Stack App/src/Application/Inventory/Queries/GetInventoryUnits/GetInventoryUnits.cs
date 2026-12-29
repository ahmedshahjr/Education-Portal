using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Inventory.Common;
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

        return await _context.InventoryUnits.AsNoTracking()
            .Where(unit => allowed == null || allowed.Contains(unit.CampusId))
            .Where(unit => requestedCampusId == null || unit.CampusId == requestedCampusId)
            .Where(unit => request.Status == null || unit.Status == request.Status)
            .OrderBy(unit => unit.SerialNumber)
            .ToDtos(_context)
            .ToListAsync(cancellationToken);
    }
}
