using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A serialized school asset, for example a laptop or a projector (EDP-68, the table <c>InventoryUnits</c>). It belongs to a campus
/// (<see cref="CampusId"/>) and to the school (<see cref="SchoolId"/>), so campus access and the tenant filter apply. A unit has at
/// most one holder at a time (the single-custodian rule): <see cref="CurrentHolderUserDetailsId"/> is set only while it is issued.
/// </summary>
public class InventoryUnit : BaseAuditableEntity, ITenantOwned
{
    public const int SerialNumberMaxLength = 50;

    public const int NameMaxLength = 100;

    public const int CategoryMaxLength = 50;

    /// <summary>The largest purchase cost accepted: one trillion less a cent. The form mirrors it exactly, so the limit is representable in JavaScript.</summary>
    public const int RetirementReasonMaxLength = 200;

    public const decimal PurchaseCostMax = 999_999_999_999.99m;

    private InventoryUnit()
    {
        // For EF Core.
        SerialNumber = string.Empty;
        Name = string.Empty;
        Category = string.Empty;
    }

    private InventoryUnit(int schoolId, int campusId, string serialNumber, string name, string category)
    {
        SchoolId = schoolId;
        CampusId = campusId;
        SerialNumber = serialNumber;
        Name = name;
        Category = category;
        Status = InventoryStatus.Available;
    }

    /// <summary>
    /// Registers an asset as available. The serial number (asset tag) is unique per campus; name and category are required.
    /// The purchase cost, purchase date and warranty expiry are optional; a warranty cannot end before the purchase.
    /// </summary>
    public static InventoryUnit Register(
        int schoolId,
        int campusId,
        string serialNumber,
        string name,
        string category,
        decimal? purchaseCost = null,
        DateOnly? purchasedOn = null,
        DateOnly? warrantyExpiresOn = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentException.ThrowIfNullOrWhiteSpace(serialNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(category);

        var serial = serialNumber.Trim();
        var itemName = name.Trim();
        var itemCategory = category.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(serial.Length, SerialNumberMaxLength, nameof(serialNumber));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(itemName.Length, NameMaxLength, nameof(name));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(itemCategory.Length, CategoryMaxLength, nameof(category));
        if (purchaseCost is { } cost)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(cost, nameof(purchaseCost));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(cost, PurchaseCostMax, nameof(purchaseCost));
        }

        if (purchasedOn is { } bought && warrantyExpiresOn is { } warranty && warranty < bought)
        {
            throw new ArgumentOutOfRangeException(nameof(warrantyExpiresOn), "The warranty cannot end before the purchase.");
        }

        var unit = new InventoryUnit(schoolId, campusId, serial, itemName, itemCategory)
        {
            PurchaseCost = purchaseCost,
            PurchasedOn = purchasedOn,
            WarrantyExpiresOn = warrantyExpiresOn,
        };
        return unit;
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public string SerialNumber { get; private set; }

    public string Name { get; private set; }

    public string Category { get; private set; }

    public InventoryStatus Status { get; private set; }

    /// <summary>What the school paid for the asset, when recorded.</summary>
    public decimal? PurchaseCost { get; private set; }

    /// <summary>The date of purchase, when recorded (a date without a time).</summary>
    public DateOnly? PurchasedOn { get; private set; }

    /// <summary>The last day of the warranty, when recorded.</summary>
    public DateOnly? WarrantyExpiresOn { get; private set; }

    /// <summary>The staff member holding the unit, set only while <see cref="InventoryStatus.Issued"/>.</summary>
    public int? CurrentHolderUserDetailsId { get; private set; }

    /// <summary>Hands the unit to a staff member. Only an available unit can be issued (single custodian).</summary>
    public void Issue(int holderUserDetailsId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(holderUserDetailsId);
        if (Status != InventoryStatus.Available)
        {
            throw new InvalidOperationException("Only an available asset can be issued.");
        }

        Status = InventoryStatus.Issued;
        CurrentHolderUserDetailsId = holderUserDetailsId;
    }

    /// <summary>Takes the unit back from its holder. It becomes available, or goes to maintenance when the inspection needs a repair.</summary>
    public void Return(bool needsRepair)
    {
        if (Status != InventoryStatus.Issued)
        {
            throw new InvalidOperationException("Only an issued asset can be returned.");
        }

        Status = needsRepair ? InventoryStatus.Maintenance : InventoryStatus.Available;
        CurrentHolderUserDetailsId = null;
    }

    /// <summary>Marks a unit repaired after maintenance: it becomes available again. Only a unit in maintenance can be finished.</summary>
    public void FinishMaintenance()
    {
        if (Status != InventoryStatus.Maintenance)
        {
            throw new InvalidOperationException("Only an asset in maintenance can be marked as repaired.");
        }

        Status = InventoryStatus.Available;
    }

    /// <summary>Why the unit was retired. Set once, when it is retired.</summary>
    public string? RetirementReason { get; private set; }

    /// <summary>Retires the unit for good with a reason. Refused while it is issued.</summary>
    public void Retire(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        var trimmed = reason.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, RetirementReasonMaxLength, nameof(reason));
        if (Status == InventoryStatus.Issued)
        {
            throw new InvalidOperationException("An issued asset cannot be retired.");
        }

        Status = InventoryStatus.Retired;
        RetirementReason = trimmed;
    }
}
