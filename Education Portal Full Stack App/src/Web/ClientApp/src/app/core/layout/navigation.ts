import { NavItem, NavSection } from '../../shared/models/navigation.models';
import { MODULE_CODES } from '../modules/modules.service';
import { AccessRight, type ModuleCode } from '../../web-api-client';

/** Who sees a menu item. The server enforces the same rule on every request; the menu only hides what would be refused. */
export type NavAccess = 'everyone' | 'administrator' | 'school-administrator' | 'school-user' | 'master-administrator' | 'parent';

export interface AppNavItem extends NavItem {
  readonly access: NavAccess;
  /** The module the item belongs to (a `MODULE_CODES` value). It is shown only when the module is on for the school. */
  readonly module?: string;
  /** Further modules that must also be on for the item to show (the route guard checks the same). */
  readonly alsoRequires?: readonly string[];
  /** The right the user needs in `module` to see the item (ADR-022). Checked only when the caller passes a rights check. */
  readonly right?: AccessRight;
  /** The items of a submenu. A submenu is shown when at least one of them is visible. */
  readonly children?: readonly AppNavItem[];
}

/** Asks whether the signed-in user has a right in a module. Supplied by the layout from `RightsService`. */
export type RightCheck = (module: ModuleCode | undefined, right: AccessRight) => boolean;

export interface AppNavSection extends NavSection {
  readonly items: readonly AppNavItem[];
}

/**
 * A collapsible submenu. It shows when at least one of its items is visible, so its own access is open and its items
 * carry the module and right checks.
 */
const group = (id: string, label: string, children: readonly AppNavItem[]): AppNavItem => ({
  id,
  label,
  icon: 'layers',
  access: 'everyone',
  children,
});


export const APP_NAV_SECTIONS: readonly AppNavSection[] = [
  {
    id: 'home',
    title: $localize`:@@nav.home:Home`,
    items: [{ id: 'dashboard', label: $localize`:@@nav.dashboard:Dashboard`, icon: 'home', route: '/', access: 'everyone' }],
  },
  {
    id: 'my-space',
    title: $localize`:@@nav.area.mySpace:My space`,
    items: [
      group('my-space', $localize`:@@nav.group.mySpace:My space`, [
        { id: 'my-teaching-day', label: $localize`:@@nav.myTeachingDay:My teaching day`, icon: 'clock', route: '/my-teaching-day', access: 'school-user', module: MODULE_CODES.timetable, right: AccessRight.View },
        { id: 'my-payslips', label: $localize`:@@nav.myPayslips:My payslips`, icon: 'file-text', route: '/my-payslips', access: 'school-user', module: MODULE_CODES.hrPayroll },
        { id: 'my-student-day', label: $localize`:@@nav.myStudentDay:My day`, icon: 'clock', route: '/my-student-day', access: 'school-user', module: MODULE_CODES.timetable, right: AccessRight.View },
        { id: 'my-timetable', label: $localize`:@@nav.myTimetable:My timetable`, icon: 'clock', route: '/my-timetable', access: 'school-user', module: MODULE_CODES.timetable, right: AccessRight.View },
        { id: 'my-homework', label: $localize`:@@nav.myHomework:My homework`, icon: 'file-text', route: '/my-homework', access: 'school-user', module: MODULE_CODES.lms, right: AccessRight.View },
        { id: 'my-attendance', label: $localize`:@@nav.myAttendance:My attendance`, icon: 'check-square', route: '/my-attendance', access: 'school-user', module: MODULE_CODES.attendance, right: AccessRight.View },
        { id: 'my-results', label: $localize`:@@nav.myResults:My results`, icon: 'check-square', route: '/my-results', access: 'school-user', module: MODULE_CODES.exams, right: AccessRight.View },
        { id: 'my-clubs', label: $localize`:@@nav.myClubs:My clubs`, icon: 'users', route: '/my-clubs', access: 'school-user', module: MODULE_CODES.clubs, right: AccessRight.View },
        { id: 'my-children', label: $localize`:@@nav.myChildren:My children`, icon: 'users', route: '/my-children', access: 'parent', module: MODULE_CODES.students },
      ]),
    ],
  },
  {
    id: 'admissions-students',
    title: $localize`:@@nav.area.admissionsStudents:Admissions & Students`,
    items: [
      group('admissions-group', $localize`:@@nav.group.admissions:Admissions`, [
        { id: 'admissions', label: $localize`:@@nav.admissions:Admissions`, icon: 'user-plus', route: '/admissions', access: 'school-user', module: MODULE_CODES.admissions, right: AccessRight.View },
        { id: 'student-admissions', label: $localize`:@@nav.studentAdmissions:Admit a student`, icon: 'user-plus', route: '/student-admissions', access: 'school-user', module: MODULE_CODES.students, right: AccessRight.Create },
      ]),
      group('students-group', $localize`:@@nav.group.students:Students`, [
        { id: 'students', label: $localize`:@@nav.students:Students`, icon: 'users', route: '/students', access: 'school-user', module: MODULE_CODES.students, right: AccessRight.View },
        { id: 'households', label: $localize`:@@nav.households:Households`, icon: 'users', route: '/households', access: 'school-user', module: MODULE_CODES.students, right: AccessRight.View },
        { id: 'student-import', label: $localize`:@@nav.studentImport:Import students`, icon: 'file-text', route: '/student-import', access: 'school-user', module: MODULE_CODES.students, right: AccessRight.Create },
        { id: 'student-import-history', label: $localize`:@@nav.studentImportHistory:Import history`, icon: 'file-text', route: '/student-import/history', access: 'school-user', module: MODULE_CODES.students, right: AccessRight.View },
      ]),
      { id: 'student-leave', label: $localize`:@@nav.studentLeave:Student leave`, icon: 'calendar', route: '/student-leave', access: 'school-user', module: MODULE_CODES.parentCommunication, right: AccessRight.View },
    ],
  },
  {
    id: 'academics',
    title: $localize`:@@nav.area.academics:Academics`,
    items: [
      group('academic-setup', $localize`:@@nav.group.setup:Setup`, [
        { id: 'academic-calendar', label: $localize`:@@nav.academicCalendar:Academic terms and calendar`, icon: 'calendar', route: '/academic-calendar', access: 'school-user', module: MODULE_CODES.academicSetup, right: AccessRight.View },
        { id: 'academics', label: $localize`:@@nav.academics:Courses and enrolments`, icon: 'book-open', route: '/academics', access: 'school-user', module: MODULE_CODES.academicSetup, right: AccessRight.View },
        { id: 'class-offerings', label: $localize`:@@nav.classOfferings:Class offerings`, icon: 'book-open', route: '/class-offerings', access: 'school-user', module: MODULE_CODES.school, right: AccessRight.View },
        { id: 'homerooms', label: $localize`:@@nav.homerooms:Homeroom sections`, icon: 'users', route: '/homerooms', access: 'school-user', module: MODULE_CODES.academicSetup, right: AccessRight.Edit },
        { id: 'clubs', label: $localize`:@@nav.clubs:Clubs and activities`, icon: 'users', route: '/clubs', access: 'school-user', module: MODULE_CODES.academicSetup, alsoRequires: [MODULE_CODES.clubs], right: AccessRight.View },
      ]),
      group('teaching', $localize`:@@nav.group.teaching:Timetable and teaching`, [
        { id: 'timetable', label: $localize`:@@nav.timetable:Timetable`, icon: 'clock', route: '/timetable', access: 'school-user', module: MODULE_CODES.timetable, right: AccessRight.View },
        { id: 'substitutes', label: $localize`:@@nav.substitutes:Substitute teachers`, icon: 'user-plus', route: '/timetable/substitutes', access: 'school-user', module: MODULE_CODES.timetable, right: AccessRight.View },
        { id: 'homework', label: $localize`:@@nav.homework:Homework`, icon: 'file-text', route: '/homework', access: 'school-user', module: MODULE_CODES.lms, right: AccessRight.View },
      ]),
      { id: 'attendance', label: $localize`:@@nav.attendance:Attendance`, icon: 'check-square', route: '/attendance', access: 'school-user', module: MODULE_CODES.attendance, right: AccessRight.View },
      group('exams-results', $localize`:@@nav.group.examsResults:Exams and results`, [
        { id: 'exams', label: $localize`:@@nav.exams:Exams`, icon: 'check-square', route: '/exams', access: 'school-user', module: MODULE_CODES.exams, right: AccessRight.View },
        { id: 'exam-terms', label: $localize`:@@nav.examTerms:Exam terms`, icon: 'check-square', route: '/exam-terms', access: 'school-user', module: MODULE_CODES.exams, right: AccessRight.View },
        { id: 'exam-reports', label: $localize`:@@nav.examReports:Report cards and broadsheet`, icon: 'file-text', route: '/exam-reports', access: 'school-user', module: MODULE_CODES.exams, right: AccessRight.View },
        { id: 'year-end-promotions', label: $localize`:@@nav.yearEndPromotions:Year-end promotion`, icon: 'check-square', route: '/year-end-promotions', access: 'school-user', module: MODULE_CODES.exams, right: AccessRight.Approve },
      ]),
    ],
  },
  {
    id: 'people',
    title: $localize`:@@nav.area.peopleHr:People & HR`,
    items: [
      group('staff', $localize`:@@nav.group.staff:Staff`, [
        { id: 'staff', label: $localize`:@@nav.staff:Staff`, icon: 'users', route: '/staff', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.View },
        { id: 'staff-onboard', label: $localize`:@@nav.staffOnboard:Onboard staff`, icon: 'user-plus', route: '/staff/onboard', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.Create },
        { id: 'staff-attendance', label: $localize`:@@nav.staffAttendance:Staff attendance`, icon: 'check-square', route: '/staff-attendance', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.View },
        { id: 'staff-leave', label: $localize`:@@nav.staffLeave:Staff leave`, icon: 'calendar', route: '/staff-leave', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.View },
      ]),
      group('payroll', $localize`:@@nav.group.payroll:Payroll and loans`, [
        { id: 'payroll-runs', label: $localize`:@@nav.payrollRuns:Payroll runs`, icon: 'wallet', route: '/payroll-runs', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.View },
        { id: 'employee-loans', label: $localize`:@@nav.employeeLoans:Employee loans`, icon: 'wallet', route: '/employee-loans', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.View },
      ]),
      group('exits', $localize`:@@nav.group.exits:Exits and clearances`, [
        { id: 'staff-clearances', label: $localize`:@@nav.staffClearances:Staff clearances`, icon: 'shield-check', route: '/staff-clearances', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.View },
        { id: 'exit-clearances', label: $localize`:@@nav.exitClearances:Staff exits`, icon: 'user-circle', route: '/exit-clearances', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.View },
      ]),
    ],
  },
  {
    id: 'finance',
    title: $localize`:@@nav.area.finance:Finance`,
    items: [
      group('fees', $localize`:@@nav.group.fees:Fees`, [
        { id: 'fee-counter', label: $localize`:@@nav.feeCounter:Fee counter`, icon: 'credit-card', route: '/fees/counter', access: 'school-user', module: MODULE_CODES.fees, right: AccessRight.Create },
        { id: 'fee-invoices', label: $localize`:@@nav.feeInvoices:Fee invoices`, icon: 'receipt', route: '/fees/invoices', access: 'school-user', module: MODULE_CODES.fees, right: AccessRight.View },
        { id: 'fee-receipts', label: $localize`:@@nav.feeReceipts:Fee receipts`, icon: 'ticket', route: '/fees/receipts', access: 'school-user', module: MODULE_CODES.fees, right: AccessRight.View },
        { id: 'fee-aging', label: $localize`:@@nav.feeAging:Overdue fees`, icon: 'clock', route: '/fees/aging', access: 'school-user', module: MODULE_CODES.fees, right: AccessRight.View },
        { id: 'fee-heads', label: $localize`:@@nav.feeHeads:Fee heads`, icon: 'table', route: '/fees/heads', access: 'school-user', module: MODULE_CODES.fees, right: AccessRight.View },
        { id: 'fee-schedules', label: $localize`:@@nav.feeSchedules:Fee schedules`, icon: 'trending-up', route: '/fees/schedules', access: 'school-user', module: MODULE_CODES.fees, right: AccessRight.View },
        { id: 'fee-concessions', label: $localize`:@@nav.feeConcessions:Fee concessions`, icon: 'pie-chart', route: '/fees/concessions', access: 'school-user', module: MODULE_CODES.fees, right: AccessRight.View },
      ]),
      group('accounting', $localize`:@@nav.group.accounting:Accounting`, [
        { id: 'chart-of-accounts', label: $localize`:@@nav.chartOfAccounts:Chart of accounts`, icon: 'book-open', route: '/chart-of-accounts', access: 'school-user', module: MODULE_CODES.accounting, right: AccessRight.View },
        { id: 'journal-vouchers', label: $localize`:@@nav.journalVouchers:Journal vouchers`, icon: 'kanban', route: '/journal-vouchers', access: 'school-user', module: MODULE_CODES.accounting, right: AccessRight.View },
        { id: 'bank-reconciliation', label: $localize`:@@nav.bankReconciliation:Bank reconciliation`, icon: 'blocks', route: '/bank-reconciliation', access: 'school-user', module: MODULE_CODES.accounting, right: AccessRight.View },
        { id: 'financial-reports', label: $localize`:@@nav.financialReports:Financial reports`, icon: 'pie-chart', route: '/financial-reports', access: 'school-user', module: MODULE_CODES.accounting, right: AccessRight.View },
        { id: 'posting-queue', label: $localize`:@@nav.postingQueue:Posting queue`, icon: 'refresh-cw', route: '/posting-queue', access: 'school-user', module: MODULE_CODES.accounting, right: AccessRight.View },
      ]),
    ],
  },
  {
    id: 'campus',
    title: $localize`:@@nav.area.campusCommunication:Campus & Communication`,
    items: [
      { id: 'calendar', label: $localize`:@@nav.calendar:School calendar`, icon: 'calendar', route: '/calendar', access: 'everyone', module: MODULE_CODES.school },
      { id: 'events', label: $localize`:@@nav.events:Events`, icon: 'calendar', route: '/events', access: 'school-user', module: MODULE_CODES.school, right: AccessRight.Create },
      { id: 'communication', label: $localize`:@@nav.communication:Communication`, icon: 'mail', route: '/communication', access: 'school-user', module: MODULE_CODES.parentCommunication, right: AccessRight.View },
      { id: 'library', label: $localize`:@@nav.library:Library`, icon: 'book-open', route: '/library', access: 'school-user', module: MODULE_CODES.library, right: AccessRight.View },
      { id: 'inventory', label: $localize`:@@nav.inventory:Inventory`, icon: 'blocks', route: '/inventory', access: 'school-user', module: MODULE_CODES.inventory, right: AccessRight.View },
      { id: 'transport', label: $localize`:@@nav.transport:Transport`, icon: 'map-pin', route: '/transport', access: 'school-user', module: MODULE_CODES.transport, right: AccessRight.View },
      group('hostel', $localize`:@@nav.group.hostel:Hostel`, [
        { id: 'hostel', label: $localize`:@@nav.hostel:Hostel`, icon: 'bed-double', route: '/hostel', access: 'school-user', module: MODULE_CODES.hostel, right: AccessRight.View },
        { id: 'hostel-out-passes', label: $localize`:@@nav.hostelOutPasses:Hostel out-passes`, icon: 'log-out', route: '/hostel/out-passes', access: 'school-user', module: MODULE_CODES.hostel, right: AccessRight.View },
      ]),
    ],
  },
  {
    id: 'administration',
    title: $localize`:@@nav.area.administration:Administration`,
    items: [
      group('access', $localize`:@@nav.group.access:Access`, [
        { id: 'people', label: $localize`:@@nav.people:Users`, icon: 'users', route: '/people', access: 'school-user', module: MODULE_CODES.staff, right: AccessRight.View },
        { id: 'roles', label: $localize`:@@nav.roles:Roles`, icon: 'key-round', route: '/roles', access: 'school-user', module: MODULE_CODES.usersRoles, right: AccessRight.View },
      ]),
      group('school-settings', $localize`:@@nav.group.schoolSettings:School settings`, [
        { id: 'school-details', label: $localize`:@@nav.schoolDetails:School details`, icon: 'file-text', route: '/settings/school-details', access: 'school-user', module: MODULE_CODES.school, right: AccessRight.View },
        { id: 'branding', label: $localize`:@@nav.branding:Branding`, icon: 'sliders-horizontal', route: '/settings/branding', access: 'administrator' },
        { id: 'school-page', label: $localize`:@@nav.schoolPage:School page`, icon: 'layout-grid', route: '/school-page', access: 'school-administrator', module: MODULE_CODES.school },
        { id: 'campuses', label: $localize`:@@nav.campuses:Campuses`, icon: 'git-branch', route: '/campuses', access: 'school-user', module: MODULE_CODES.campus, right: AccessRight.View },
        { id: 'campus-codes', label: $localize`:@@nav.campusCodes:Campus codes`, icon: 'git-fork', route: '/settings/campus-codes', access: 'school-user', module: MODULE_CODES.campus, right: AccessRight.View },
      ]),
      group('governance', $localize`:@@nav.group.governance:Governance and system`, [
        { id: 'data-locks', label: $localize`:@@nav.dataLocks:Period data locks`, icon: 'lock', route: '/data-locks', access: 'school-user', module: MODULE_CODES.dataLocks, right: AccessRight.View },
        { id: 'audit', label: $localize`:@@nav.audit:Change history`, icon: 'file-text', route: '/audit', access: 'everyone', right: AccessRight.ViewHistory },
        { id: 'sync-conflicts', label: $localize`:@@nav.syncConflicts:Sync status & conflicts`, icon: 'refresh-cw', route: '/sync-conflicts', access: 'school-user', module: MODULE_CODES.offlineSync, right: AccessRight.View },
        { id: 'subscription', label: $localize`:@@nav.subscription:My subscription`, icon: 'layers', route: '/subscription', access: 'school-administrator' },
      ]),
    ],
  },
  {
    id: 'master-tenants',
    title: $localize`:@@nav.area.masterTenants:Tenants`,
    items: [
      { id: 'schools', label: $localize`:@@nav.schools:Schools`, icon: 'layers', route: '/schools', access: 'master-administrator' },
      { id: 'school-requests', label: $localize`:@@nav.schoolRequests:School requests`, icon: 'inbox', route: '/school-requests', access: 'master-administrator' },
      { id: 'add-on-requests', label: $localize`:@@nav.addOnRequests:Add-on requests`, icon: 'inbox', route: '/add-on-requests', access: 'master-administrator' },
    ],
  },
  {
    id: 'master-catalog',
    title: $localize`:@@nav.area.masterCatalog:Catalog & Regions`,
    items: [
      { id: 'modules', label: $localize`:@@nav.modules:Modules`, icon: 'blocks', route: '/modules', access: 'master-administrator' },
      { id: 'countries', label: $localize`:@@nav.countries:Countries and languages`, icon: 'globe', route: '/countries', access: 'master-administrator' },
      { id: 'country-packs', label: $localize`:@@nav.countryPacks:Country packs`, icon: 'globe', route: '/country-packs', access: 'master-administrator' },
    ],
  },
  {
    id: 'master-billing',
    title: $localize`:@@nav.area.masterBilling:Billing`,
    items: [
      { id: 'pricing', label: $localize`:@@nav.pricing:Plans and prices`, icon: 'wallet', route: '/pricing', access: 'master-administrator' },
      { id: 'invoices', label: $localize`:@@nav.invoices:Invoices`, icon: 'receipt', route: '/invoices', access: 'master-administrator' },
    ],
  },
  {
    id: 'master-tools',
    title: $localize`:@@nav.area.masterTools:Settings & Tools`,
    items: [{ id: 'development-data', label: $localize`:@@nav.developmentData:Development data`, icon: 'wrench', route: '/development-data', access: 'master-administrator' }],
  },
];

/** The route of a menu item by its id, found at any depth (inside a group too). Used by the tests. */
export function navRouteOf(id: string): string {
  const find = (items: readonly AppNavItem[]): string | undefined => {
    for (const item of items) {
      if (item.id === id) {
        return item.route;
      }
      const inChildren = item.children ? find(item.children) : undefined;
      if (inChildren !== undefined) {
        return inChildren;
      }
    }
    return undefined;
  };
  const route = find(APP_NAV_SECTIONS.flatMap((section) => section.items));
  if (route === undefined) {
    throw new Error(`no menu item with a route for id ${id}`);
  }
  return route;
}

/**
 * The sections and items the user may see, without empty sections. An item of a module is shown only when the module is
 * in `enabledModules` (the modules switched on for the school).
 */
export function visibleNavSections(
  sections: readonly AppNavSection[],
  isAdministrator: boolean,
  isMaster: boolean,
  enabledModules: ReadonlySet<string>,
  can?: RightCheck,
  isParent = false
): readonly AppNavSection[] {
  const accessAllowed = (item: AppNavItem): boolean => {
    switch (item.access) {
      case 'everyone':
        return true;
      case 'parent':
        return isParent;
      case 'administrator':
        return isAdministrator;
      case 'school-administrator':
        return isAdministrator && !isMaster;
      case 'school-user':
        // Any signed-in school user; the item's module and right decide the rest (the server checks each request).
        return !isMaster;
      case 'master-administrator':
        return isAdministrator && isMaster;
    }
  };

  const allowed = (item: AppNavItem): boolean =>
    (item.module === undefined || enabledModules.has(item.module)) &&
    (item.alsoRequires ?? []).every((module) => enabledModules.has(module)) &&
    // An item that needs a right is hidden unless the caller can answer the question (fail closed).
    (item.right === undefined || (can !== undefined && can(item.module as ModuleCode | undefined, item.right))) &&
    accessAllowed(item);

  const visibleItem = (item: AppNavItem): AppNavItem | null => {
    if (!allowed(item)) {
      return null;
    }
    if (item.children) {
      const children = item.children.filter(allowed);
      return children.length > 0 ? { ...item, children } : null;
    }
    return item;
  };

  return sections
    .map((section) => ({ ...section, items: section.items.map(visibleItem).filter((item): item is AppNavItem => item !== null) }))
    .filter((section) => section.items.length > 0);
}
