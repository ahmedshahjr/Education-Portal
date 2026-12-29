using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Inventory.Common;
using EducationPortal.Domain.Enums;
using FluentValidation;

namespace EducationPortal.Application.Inventory.Queries.GetInventoryUnit;

/// <summary>
/// One serialized asset, for its own page (EDP-124). Needs the Inventory module and the View right on the asset's campus.
/// Another school's asset is not found.
/// </summary>
[Authorize(Module = ModuleCode.Inventory, Right = AccessRight.View)]
public record GetInventoryUnitQuery
{
    public Guid UnitId { get; init; }
}

public class GetInventoryUnitQueryValidator : AbstractValidator<GetInventoryUnitQuery>
{
    public GetInventoryUnitQueryValidator()
    {
        RuleFor(q => q.UnitId).NotEqual(Guid.Empty);
    }
}

public class GetInventoryUnitQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetInventoryUnitQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<InventoryUnitDto> Handle(GetInventoryUnitQuery request, CancellationToken cancellationToken)
    {
        // The filtered query makes another school's asset a 404 before any campus check.
        var unitId = await _context.InventoryUnits.ResolveIdAsync(request.UnitId, cancellationToken);
        var unit = _context.InventoryUnits.AsNoTracking().Where(u => u.Id == unitId);
        var campusId = await unit.Select(u => u.CampusId).SingleAsync(cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Inventory, AccessRight.View, cancellationToken);

        return await unit.ToDtos(_context).SingleAsync(cancellationToken);
    }
}
