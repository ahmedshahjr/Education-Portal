import { DataLockGroup, DataLockSection, PeriodLockChangeKind } from '../../web-api-client';


/** The translated name of each lock section (EDP-6). Every section is named here, so a new section is a compile error. */
export function sectionLabel(section: DataLockSection): string {
  switch (section) {
    case DataLockSection.AdmissionsEnquiries:
      return $localize`:@@dataLocks.section.admissionsEnquiries:Admissions: enquiries and follow-ups`;
    case DataLockSection.AdmissionsDecisions:
      return $localize`:@@dataLocks.section.admissionsDecisions:Admissions: approve and enrol`;
    case DataLockSection.StudentsJoining:
      return $localize`:@@dataLocks.section.studentsJoining:Students: admission and joining date`;
    case DataLockSection.StudentsProfile:
      return $localize`:@@dataLocks.section.studentsProfile:Students: core profile and regional IDs`;
    case DataLockSection.StudentsEnrolments:
      return $localize`:@@dataLocks.section.studentsEnrolments:Students: section enrolments and transfers`;
    case DataLockSection.StudentsWithdrawals:
      return $localize`:@@dataLocks.section.studentsWithdrawals:Students: transfer certificates and status`;
    case DataLockSection.AttendanceStudentDaily:
      return $localize`:@@dataLocks.section.attendanceStudentDaily:Attendance: daily student register`;
    case DataLockSection.AttendanceStudentLeaves:
      return $localize`:@@dataLocks.section.attendanceStudentLeaves:Attendance: student leave records`;
    case DataLockSection.ExamsMarkSheets:
      return $localize`:@@dataLocks.section.examsMarkSheets:Exams: mark entry and submissions`;
    case DataLockSection.ExamsPublishing:
      return $localize`:@@dataLocks.section.examsPublishing:Exams: publishing and results`;
    case DataLockSection.ExamsPromotions:
      return $localize`:@@dataLocks.section.examsPromotions:Exams: year-end promotions`;
    case DataLockSection.FeesBilling:
      return $localize`:@@dataLocks.section.feesBilling:Fees: schedules and invoices`;
    case DataLockSection.FeesConcessions:
      return $localize`:@@dataLocks.section.feesConcessions:Fees: discounts and scholarships`;
    case DataLockSection.FeesCollection:
      return $localize`:@@dataLocks.section.feesCollection:Fees: receipts and reversals`;
    case DataLockSection.AccountingVouchers:
      return $localize`:@@dataLocks.section.accountingVouchers:Accounting: journal entries`;
    case DataLockSection.AccountingReconciliation:
      return $localize`:@@dataLocks.section.accountingReconciliation:Accounting: bank and gateway reconciliation`;
    case DataLockSection.HrStaffAttendanceAndLeaves:
      return $localize`:@@dataLocks.section.hrStaffAttendanceAndLeaves:HR: staff attendance and leaves`;
    case DataLockSection.HrPayrollRuns:
      return $localize`:@@dataLocks.section.hrPayrollRuns:HR: payroll runs and loan recovery`;
    case DataLockSection.LibraryCirculation:
      return $localize`:@@dataLocks.section.libraryCirculation:Library: loans, returns and write-offs`;
    case DataLockSection.InventoryCustody:
      return $localize`:@@dataLocks.section.inventoryCustody:Inventory: asset custody and retirement`;
  }
}

/** What a history entry records. */
export function changeKindLabel(kind: PeriodLockChangeKind): string {
  switch (kind) {
    case PeriodLockChangeKind.CutoffChanged:
      return $localize`:@@dataLocks.changeCutoff:Cutoff date changed`;
    case PeriodLockChangeKind.TemporaryUnlockGranted:
      return $localize`:@@dataLocks.changeUnlock:Temporary unlock granted`;
    case PeriodLockChangeKind.ManuallyRelocked:
      return $localize`:@@dataLocks.changeRelock:Closed again`;
  }
}

/** The module group a lock section belongs to, for grouping and the module group filter (EDP-6). */
/** The module group of each section (EDP-6). Every section is in exactly one group; a new section is a compile error here. */
export function groupOfSection(section: DataLockSection): DataLockGroup {
  switch (section) {
    case DataLockSection.AdmissionsEnquiries:
    case DataLockSection.AdmissionsDecisions:
      return DataLockGroup.Admissions;
    case DataLockSection.StudentsJoining:
    case DataLockSection.StudentsProfile:
    case DataLockSection.StudentsEnrolments:
    case DataLockSection.StudentsWithdrawals:
      return DataLockGroup.Students;
    case DataLockSection.AttendanceStudentDaily:
    case DataLockSection.AttendanceStudentLeaves:
      return DataLockGroup.Attendance;
    case DataLockSection.ExamsMarkSheets:
    case DataLockSection.ExamsPublishing:
    case DataLockSection.ExamsPromotions:
      return DataLockGroup.Exams;
    case DataLockSection.FeesBilling:
    case DataLockSection.FeesConcessions:
    case DataLockSection.FeesCollection:
      return DataLockGroup.Fees;
    case DataLockSection.AccountingVouchers:
    case DataLockSection.AccountingReconciliation:
      return DataLockGroup.Accounting;
    case DataLockSection.HrStaffAttendanceAndLeaves:
    case DataLockSection.HrPayrollRuns:
      return DataLockGroup.HrPayroll;
    case DataLockSection.LibraryCirculation:
      return DataLockGroup.Library;
    case DataLockSection.InventoryCustody:
      return DataLockGroup.Inventory;
    default:
      throw new Error(`Unknown lock section ${String(section)}`);
  }
}

/** Every module group, in the order the group lock lists them. */
export const LOCK_GROUPS: readonly DataLockGroup[] = [
  DataLockGroup.Admissions,
  DataLockGroup.Students,
  DataLockGroup.Attendance,
  DataLockGroup.Exams,
  DataLockGroup.Fees,
  DataLockGroup.Accounting,
  DataLockGroup.HrPayroll,
  DataLockGroup.Library,
  DataLockGroup.Inventory,
];

/** The translated name of a module group. */
export function groupLabel(group: DataLockGroup): string {
  switch (group) {
    case DataLockGroup.Admissions:
      return $localize`:@@dataLocks.group.admissions:Admissions`;
    case DataLockGroup.Students:
      return $localize`:@@dataLocks.group.students:Students`;
    case DataLockGroup.Attendance:
      return $localize`:@@dataLocks.group.attendance:Attendance`;
    case DataLockGroup.Exams:
      return $localize`:@@dataLocks.group.exams:Exams`;
    case DataLockGroup.Fees:
      return $localize`:@@dataLocks.group.fees:Fees`;
    case DataLockGroup.Accounting:
      return $localize`:@@dataLocks.group.accounting:Accounting`;
    case DataLockGroup.HrPayroll:
      return $localize`:@@dataLocks.group.hr:HR and payroll`;
    case DataLockGroup.Library:
      return $localize`:@@dataLocks.group.library:Library`;
    case DataLockGroup.Inventory:
      return $localize`:@@dataLocks.group.inventory:Inventory`;
    default:
      throw new Error(`Unknown module group ${String(group)}`);
  }
}

/** The translated module group of a section. */
export function moduleGroupLabel(section: DataLockSection): string {
  return groupLabel(groupOfSection(section));
}
