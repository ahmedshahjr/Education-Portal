import { InventoryStatus } from '../../web-api-client';

/** Field limits of an asset, the same as the server's (InventoryUnit and AssetCustodyLog). The form checks them before any request. */
export const SERIAL_NUMBER_MAX_LENGTH = 50;
export const ASSET_NAME_MAX_LENGTH = 100;
export const ASSET_CATEGORY_MAX_LENGTH = 50;
export const CONDITION_MAX_LENGTH = 200;
/** The largest purchase cost accepted, the same as the server's InventoryUnit.PurchaseCostMax (one trillion less a cent). */
export const PURCHASE_COST_MAX = 999999999999.99;
/** A write-off reason: the server stores it after a "Written off: " prefix in the same 200 characters (WriteOffIssuedInventoryUnitCommandValidator). */
export const WRITE_OFF_REASON_MAX_LENGTH = CONDITION_MAX_LENGTH - 'Written off: '.length;

/** The status of an asset as text for the badge, in the page's language. */
export function statusLabel(status: InventoryStatus): string {
  switch (status) {
    case InventoryStatus.Available:
      return $localize`:@@inventory.status.available:Available`;
    case InventoryStatus.Issued:
      return $localize`:@@inventory.status.issued:Issued`;
    case InventoryStatus.Maintenance:
      return $localize`:@@inventory.status.maintenance:Maintenance`;
    case InventoryStatus.Retired:
      return $localize`:@@inventory.status.retired:Retired`;
    default:
      return String(status);
  }
}
