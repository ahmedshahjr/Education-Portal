import { InventoryStatus, UserType } from '../../web-api-client';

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

/** The kind of person who holds an asset, as text in the page's language. */
export function userTypeLabel(type: UserType): string {
  switch (type) {
    case UserType.Principal:
      return $localize`:@@inventory.userType.principal:Principal`;
    case UserType.Teacher:
      return $localize`:@@inventory.userType.teacher:Teacher`;
    case UserType.Staff:
      return $localize`:@@inventory.userType.staff:Staff`;
    case UserType.Student:
      return $localize`:@@inventory.userType.student:Student`;
    case UserType.Parent:
      return $localize`:@@inventory.userType.parent:Parent`;
    default:
      return String(type);
  }
}

/** The HR exit impact of an asset held by a person, as text: whether the holder's open exit clearance waits for it. */
export function hrExitImpactLabel(blocksHrExit: boolean): string {
  return blocksHrExit
    ? $localize`:@@inventory.custody.blocksExit:Blocks HR exit`
    : $localize`:@@inventory.custody.noExit:No open HR exit`;
}

/** The register filters: a status, a category and a custodian (the holder's public id). Null means no filter on that field. */
export interface AssetRegisterFilter {
  readonly status: InventoryStatus | null;
  readonly category: string | null;
  readonly holderId: string | null;
}

/** The assets that pass every filter that is set. The search box is applied by the table to the text of every column. */
export function filterAssets<T extends { status: InventoryStatus; category: string; holderId?: string | null }>(
  units: readonly T[],
  filter: AssetRegisterFilter,
): T[] {
  return units.filter(
    (unit) =>
      (filter.status === null || unit.status === filter.status) &&
      (filter.category === null || unit.category === filter.category) &&
      (filter.holderId === null || unit.holderId === filter.holderId),
  );
}
