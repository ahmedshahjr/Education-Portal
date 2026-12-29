import {
  NonTeachingDepartment,
  StaffComplianceStatus,
  StaffContractType,
  StaffEmploymentStatus,
  StaffProfileListItemDto,
} from '../../web-api-client';

/** The filters the directory applies to the loaded list; null means "any". */
export interface StaffFilters {
  readonly campusId: string | null;
  readonly department: NonTeachingDepartment | null;
  readonly contract: StaffContractType | null;
  readonly status: StaffEmploymentStatus | null;
  readonly compliance: StaffComplianceStatus | null;
}

export const NO_STAFF_FILTERS: StaffFilters = { campusId: null, department: null, contract: null, status: null, compliance: null };

export function filterStaff(staff: readonly StaffProfileListItemDto[], filters: StaffFilters): readonly StaffProfileListItemDto[] {
  return staff.filter(
    (s) =>
      (filters.campusId === null || s.campusId === filters.campusId) &&
      // NSwag types the nullable department as a generated class; the value on the wire is the enum's name.
      (filters.department === null || (s.department as unknown) === filters.department) &&
      (filters.contract === null || s.contractType === filters.contract) &&
      (filters.status === null || s.status === filters.status) &&
      (filters.compliance === null || s.compliance === filters.compliance),
  );
}

/** Up to two initials, for the avatar beside a name. */
export function initials(firstName: string, lastName: string): string {
  return `${firstName.trim().charAt(0)}${lastName.trim().charAt(0)}`.toUpperCase();
}
