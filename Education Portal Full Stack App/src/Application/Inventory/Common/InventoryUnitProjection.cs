using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Entities;

namespace EducationPortal.Application.Inventory.Common;

/// <summary>How an asset is read for the screens: the same shape for the register and for one asset.</summary>
internal static class InventoryUnitProjection
{
    /// <summary>Projects the assets with their campus and current holder. The order of <paramref name="query"/> is kept.</summary>
    public static IQueryable<InventoryUnitDto> ToDtos(this IQueryable<InventoryUnit> query, IApplicationDbContext context) =>
        query.Select(unit => new InventoryUnitDto(
            unit.PublicId,
            context.Campuses.Where(c => c.Id == unit.CampusId).Select(c => c.PublicId).First(),
            unit.SerialNumber,
            unit.Name,
            unit.Category,
            unit.Status,
            context.UserDetails.Where(h => h.Id == unit.CurrentHolderUserDetailsId).Select(h => (Guid?)h.PublicId).FirstOrDefault(),
            context.UserDetails.Where(h => h.Id == unit.CurrentHolderUserDetailsId).Select(h => h.FirstName + " " + h.LastName).FirstOrDefault(),
            unit.PurchaseCost,
            unit.PurchasedOn,
            unit.WarrantyExpiresOn,
            unit.RetirementReason));
}
