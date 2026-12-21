using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Inventory.Queries.GetAssetCustodyHistory;

/// <summary>
/// The custody history of one asset: every period it was issued, newest first, with the holder, the dates and the
/// conditions at handover and at return (EDP-68). Needs the Inventory module and the View right on the asset's campus.
/// </summary>
[Authorize(Module = ModuleCode.Inventory, Right = AccessRight.View)]
public record GetAssetCustodyHistoryQuery
{
    /// <summary>The asset (public id). Refused when the asset is not in the school or the user may not view its campus.</summary>
    public Guid UnitId { get; init; }
}

/// <summary>One custody period. The return fields are empty while the asset is still with this holder.</summary>
public sealed record AssetCustodyPeriodDto(
    Guid HolderId,
    string HolderName,
    DateOnly IssuedOn,
    string IssueCondition,
    DateOnly? ReturnedOn,
    string? ReturnCondition);

public class GetAssetCustodyHistoryQueryValidator : AbstractValidator<GetAssetCustodyHistoryQuery>
{
    public GetAssetCustodyHistoryQueryValidator()
    {
        RuleFor(q => q.UnitId).NotEqual(Guid.Empty);
    }
}

public class GetAssetCustodyHistoryQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;

    public GetAssetCustodyHistoryQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess)
    {
        _context = context;
        _campusAccess = campusAccess;
    }

    public async Task<IReadOnlyList<AssetCustodyPeriodDto>> Handle(GetAssetCustodyHistoryQuery request, CancellationToken cancellationToken)
    {
        var unitId = await _context.InventoryUnits.ResolveIdAsync(request.UnitId, cancellationToken);
        var campusId = await _context.InventoryUnits
            .Where(u => u.Id == unitId)
            .Select(u => u.CampusId)
            .SingleAsync(cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Inventory, AccessRight.View, cancellationToken);

        return await (
            from log in _context.AssetCustodyLogs.AsNoTracking()
            join holder in _context.UserDetails.AsNoTracking() on log.UserDetailsId equals holder.Id
            where log.InventoryUnitId == unitId
            orderby log.IssuedOn descending, log.Id descending
            select new AssetCustodyPeriodDto(
                holder.PublicId,
                holder.FirstName + " " + holder.LastName,
                log.IssuedOn,
                log.IssueCondition,
                log.ReturnedOn,
                log.ReturnCondition)).ToListAsync(cancellationToken);
    }
}
