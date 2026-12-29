import type { BadgeTone } from '../../shared/components/status-badge/status-badge.component';
import { HolderDepartment, InventoryStatus, NonTeachingDepartment, UserType } from '../../web-api-client';
import { departmentLabel } from '../staff/staff.logic';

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

/**
 * The holder's department as text, or null when the holder has no staff record. NSwag emits a nullable enum reference as a class,
 * so the value is cast to the enum (the same cast as staff.logic departmentForApi); at runtime it is the enum's name.
 */
export function holderDepartmentText(department: HolderDepartment | undefined): string | null {
  return department ? departmentLabel(department as unknown as NonTeachingDepartment) : null;
}

/** The colour of a status badge: available is good, issued is in use, maintenance waits, retired is closed. */
export function statusTone(status: InventoryStatus): BadgeTone {
  switch (status) {
    case InventoryStatus.Available:
      return 'success';
    case InventoryStatus.Issued:
      return 'primary';
    case InventoryStatus.Maintenance:
      return 'warning';
    case InventoryStatus.Retired:
      return 'error';
    default:
      return 'primary';
  }
}

/** The colour of the HR exit badge: a warning while the holder's exit waits for the asset. */
export function hrExitTone(blocksHrExit: boolean): BadgeTone {
  return blocksHrExit ? 'warning' : 'success';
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

/** The server's limit for the reason of a disposal (InventoryUnit.RetirementReasonMaxLength). */
export const RETIRE_REASON_MAX_LENGTH = 200;

/** The cost as text in the culture, or null when none is recorded. */
export function formatCost(cost: number | null | undefined, culture: string): string | null {
  return cost === undefined || cost === null ? null : new Intl.NumberFormat(culture, { minimumFractionDigits: 2 }).format(cost);
}
