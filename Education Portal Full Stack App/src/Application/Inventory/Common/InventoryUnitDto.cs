using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Inventory.Common;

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
