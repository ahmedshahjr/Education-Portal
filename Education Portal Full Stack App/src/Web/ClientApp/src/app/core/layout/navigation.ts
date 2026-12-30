import { AppIconName, NavItem, NavSection } from '../../shared/models/navigation.models';
import { MODULE_CODES } from '../modules/modules.service';
import { AccessRight, type ModuleCode } from '../../web-api-client';
import { isInAudience, type NavAccess } from './audience';

export type { NavAccess } from './audience';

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
/** A menu section: a heading and its items. */
const section = (id: string, title: string, items: readonly AppNavItem[]): AppNavSection => ({ id, title, items });

const group = (id: string, label: string, icon: AppIconName, children: readonly AppNavItem[]): AppNavItem => ({
  id,
  label,
  icon,
  access: 'everyone',
  children,
});


export const APP_NAV_SECTIONS: readonly AppNavSection[] = [
  section('home', $localize`:@@nav.home:Home`, [{ id: 'dashboard', label: $localize`:@@nav.dashboard:Dashboard`, icon: 'home', route: '/', access: 'everyone' }]),
  section('my-space', $localize`:@@nav.area.mySpace:My space`, [
      group('my-space', $localize`:@@nav.group.mySpace:My space`, 'sparkles', [
        { id: 'my-teaching-day', label: $localize`:@@nav.myTeachingDay:My teaching day`, icon: 'presentation', route: '/my-teaching-day', access: 'staff-member', module: MODULE_CODES.timetable, right: AccessRight.View },
        { id: 'my-payslips', label: $localize`:@@nav.myPayslips:My payslips`, icon: 'file-text', route: '/my-payslips', access: 'staff-member', module: MODULE_CODES.hrPayroll },
        { id: 'my-loans', label: $localize`:@@nav.myLoans:My loans`, icon: 'piggy-bank', route: '/my-loans', access: 'school-user', module: MODULE_CODES.hrPayroll },
        { id: 'my-student-day', label: $localize`:@@nav.myStudentDay:My day`, icon: 'sunrise', route: '/my-student-day', access: 'student', module: MODULE_CODES.timetable, right: AccessRight.View },
        { id: 'my-timetable', label: $localize`:@@nav.myTimetable:My timetable`, icon: 'calendar-clock', route: '/my-timetable', access: 'student', module: MODULE_CODES.timetable, right: AccessRight.View },
        { id: 'my-homework', label: $localize`:@@nav.myHomework:My homework`, icon: 'pen-line', route: '/my-homework', access: 'student', module: MODULE_CODES.lms, right: AccessRight.View },
        { id: 'my-attendance', label: $localize`:@@nav.myAttendance:My attendance`, icon: 'clipboard-check', route: '/my-attendance', access: 'student', module: MODULE_CODES.attendance, right: AccessRight.View },
        { id: 'my-results', label: $localize`:@@nav.myResults:My results`, icon: 'award', route: '/my-results', access: 'student', module: MODULE_CODES.exams, right: AccessRight.View },
        { id: 'my-clubs', label: $localize`:@@nav.myClubs:My clubs`, icon: 'trophy', route: '/my-clubs', access: 'student', module: MODULE_CODES.clubs, right: AccessRight.View },
        { id: 'my-borrowed-books', label: $localize`:@@nav.myBorrowedBooks:My borrowed books`, icon: 'book-copy', route: '/my-borrowed-books', access: 'school-user', module: MODULE_CODES.library },
        { id: 'my-borrowed-books-student', label: $localize`:@@nav.myBorrowedBooks:My borrowed books`, icon: 'book-up', route: '/my-borrowed-books', access: 'student', module: MODULE_CODES.library },
        { id: 'my-children', label: $localize`:@@nav.myChildren:My children`, icon: 'contact', route: '/my-children', access: 'parent', module: MODULE_CODES.students },
      ]),
  ]),
  section('admissions-students', $localize`:@@nav.area.admissionsStudents:Admissions & Students`, [
      group('admissions-group', $localize`:@@nav.group.admissions:Admissions`, 'door-open', [
        { id: 'admissions', label: $localize`:@@nav.admissions:Admissions`, icon: 'user-plus', route: '/admissions', access: 'school-user', module: MODULE_CODES.admissions, right: AccessRight.View },
        { id: 'admission-documents', label: $localize`:@@nav.admissionDocuments:Admission documents`, icon: 'file-stack', route: '/admission-documents', access: 'school-user', module: MODULE_CODES.admissions, right: AccessRight.View },
        { id: 'student-admissions', label: $localize`:@@nav.studentAdmissions:Admit a student`, icon: 'user-round-plus', route: '/student-admissions', access: 'school-user', module: MODULE_CODES.students, right: AccessRight.Create },
      ]),
      group('students-group', $localize`:@@nav.group.students:Students`, 'graduation-cap', [
        { id: 'students', label: $localize`:@@nav.students:Students`, icon: 'users', route: '/students', access: 'school-user', module: MODULE_CODES.students, right: AccessRight.View },
        { id: 'households', label: $localize`:@@nav.households:Households`, icon: 'house', route: '/households', access: 'school-user', module: MODULE_CODES.students, right: AccessRight.View },
        { id: 'student-import', label: $localize`:@@nav.studentImport:Import students`, icon: 'upload', route: '/student-import', access: 'school-user', module: MODULE_CODES.students, right: AccessRight.Create },
        { id: 'student-import-history', label: $localize`:@@nav.studentImportHistory:Import history`, icon: 'history', route: '/student-import/history', access: 'school-user', module: MODULE_CODES.students, right: AccessRight.View },
      ]),
      { id: 'student-leave', label: $localize`:@@nav.studentLeave:Student leave`, icon: 'umbrella', route: '/student-leave', access: 'school-user', module: MODULE_CODES.parentCommunication, right: AccessRight.View },
  ]),
  section('academics', $localize`:@@nav.area.academics:Academics`, [
      group('academic-setup', $localize`:@@nav.group.setup:Setup`, 'school', [
        { id: 'academic-calendar', label: $localize`:@@nav.academicCalendar:Academic terms and calendar`, icon: 'calendar-days', route: '/academic-calendar', access: 'school-user', module: MODULE_CODES.academicSetup, right: AccessRight.View },
        { id: 'academics', label: $localize`:@@nav.academics:Courses and enrolments`, icon: 'book-open', route: '/academics', access: 'school-user', module: MODULE_CODES.academicSetup, right: AccessRight.View },
        { id: 'class-offerings', label: $localize`:@@nav.classOfferings:Class offerings`, icon: 'book-marked', route: '/class-offerings', access: 'school-user', module: MODULE_CODES.school, right: AccessRight.View },
        { id: 'homerooms', label: $localize`:@@nav.homerooms:Homeroom sections`, icon: 'users-round', route: '/homerooms', access: 'school-user', module: MODULE_CODES.academicSetup, right: AccessRight.Edit },
        { id: 'clubs', label: $localize`:@@nav.clubs:Clubs and activities`, icon: 'handshake', route: '/clubs', access: 'school-user', module: MODULE_CODES.academicSetup, alsoRequires: [MODULE_CODES.clubs], right: AccessRight.View },
        { id: 'club-join-requests', label: $localize`:@@nav.clubJoinRequests:Club join requests`, icon: 'message-circle', route: '/clubs/join-requests', access: 'school-user', module: MODULE_CODES.academicSetup, alsoRequires: [MODULE_CODES.clubs], right: AccessRight.View },
      ]),
      group('teaching', $localize`:@@nav.group.teaching:Timetable and teaching`, 'monitor', [
        { id: 'timetable', label: $localize`:@@nav.timetable:Timetable`, icon: 'clock', route: '/timetable', access: 'school-user', module: MODULE_CODES.timetable, right: AccessRight.View },
        { id: 'substitutes', label: $localize`:@@nav.substitutes:Substitute teachers`, icon: 'user-check', route: '/timetable/substitutes', access: 'school-user', module: MODULE_CODES.timetable, right: AccessRight.View },
        { id: 'homework', label: $localize`:@@nav.homework:Homework`, icon: 'notebook', route: '/homework', access: 'school-user', module: MODULE_CODES.lms, right: AccessRight.View },
      ]),
      { id: 'attendance', label: $localize`:@@nav.attendance:Attendance`, icon: 'check-square', route: '/attendance', access: 'school-user', module: MODULE_CODES.attendance, right: AccessRight.View },
      { id: 'attendance-corrections', label: $localize`:@@nav.attendanceCorrections:Correction audit log`, icon: 'file-search', route: '/attendance/corrections', access: 'school-user', module: MODULE_CODES.attendance, right: AccessRight.View },
      group('exams-results', $localize`:@@nav.group.examsResults:Exams and results`, 'flag', [
        { id: 'exams', label: $localize`:@@nav.exams:Exams`, icon: 'file-check', route: '/exams', access: 'school-user', module: MODULE_CODES.exams, right: AccessRight.View },
        { id: 'exam-terms', label: $localize`:@@nav.examTerms:Exam terms`, icon: 'calendar-check', route: '/exam-terms', access: 'school-user', module: MODULE_CODES.exams, right: AccessRight.View },
        { id: 'mark-sheets', label: $localize`:@@nav.markSheets:Mark sheets`, icon: 'table', route: '/mark-sheets', access: 'school-user', module: MODULE_CODES.exams, right: AccessRight.View },
        { id: 'exam-reports', label: $localize`:@@nav.examReports:Report cards and broadsheet`, icon: 'file-spreadsheet', route: '/exam-reports', access: 'school-user', module: MODULE_CODES.exams, right: AccessRight.View },
        { id: 'year-end-promotions', label: $localize`:@@nav.yearEndPromotions:Year-end promotion`, icon: 'arrow-up-from-line', route: '/year-end-promotions', access: 'school-user', module: MODULE_CODES.exams, right: AccessRight.Approve },
      ]),
  ]),
  section('people', $localize`:@@nav.area.peopleHr:People & HR`, [
      group('staff', $localize`:@@nav.group.staff:Staff`, 'briefcase', [
        { id: 'staff', label: $localize`:@@nav.staff:Staff`, icon: 'id-card', route: '/staff', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.View },
        { id: 'staff-onboard', label: $localize`:@@nav.staffOnboard:Onboard staff`, icon: 'user-cog', route: '/staff/onboard', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.Create },
        { id: 'staff-attendance', label: $localize`:@@nav.staffAttendance:Staff attendance`, icon: 'fingerprint', route: '/staff-attendance', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.View },
        { id: 'staff-leave', label: $localize`:@@nav.staffLeave:Staff leave`, icon: 'calendar-off', route: '/staff-leave', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.View },
      ]),
      group('payroll', $localize`:@@nav.group.payroll:Payroll and loans`, 'coins', [
        { id: 'payroll-runs', label: $localize`:@@nav.payrollRuns:Payroll runs`, icon: 'banknote', route: '/payroll-runs', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.View },
        { id: 'employee-loans', label: $localize`:@@nav.employeeLoans:Employee loans`, icon: 'hand-coins', route: '/employee-loans', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.View },
      ]),
      group('exits', $localize`:@@nav.group.exits:Exits and clearances`, 'door-closed', [
        { id: 'staff-clearances', label: $localize`:@@nav.staffClearances:Staff clearances`, icon: 'shield-check', route: '/staff-clearances', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.View },
        { id: 'exit-clearances', label: $localize`:@@nav.exitClearances:Staff exits`, icon: 'log-out', route: '/exit-clearances', access: 'school-user', module: MODULE_CODES.hrPayroll, right: AccessRight.View },
      ]),
  ]),
  section('finance', $localize`:@@nav.area.finance:Finance`, [
      group('fees', $localize`:@@nav.group.fees:Fees`, 'wallet', [
        { id: 'fee-counter', label: $localize`:@@nav.feeCounter:Fee counter`, icon: 'credit-card', route: '/fees/counter', access: 'school-user', module: MODULE_CODES.fees, right: AccessRight.Create },
        { id: 'fee-invoices', label: $localize`:@@nav.feeInvoices:Fee invoices`, icon: 'receipt', route: '/fees/invoices', access: 'school-user', module: MODULE_CODES.fees, right: AccessRight.View },
        { id: 'fee-receipts', label: $localize`:@@nav.feeReceipts:Fee receipts`, icon: 'receipt-text', route: '/fees/receipts', access: 'school-user', module: MODULE_CODES.fees, right: AccessRight.View },
        { id: 'fee-aging', label: $localize`:@@nav.feeAging:Overdue fees`, icon: 'hourglass', route: '/fees/aging', access: 'school-user', module: MODULE_CODES.fees, right: AccessRight.View },
        { id: 'fee-heads', label: $localize`:@@nav.feeHeads:Fee heads`, icon: 'list-checks', route: '/fees/heads', access: 'school-user', module: MODULE_CODES.fees, right: AccessRight.View },
        { id: 'fee-schedules', label: $localize`:@@nav.feeSchedules:Fee schedules`, icon: 'calendar-sync', route: '/fees/schedules', access: 'school-user', module: MODULE_CODES.fees, right: AccessRight.View },
        { id: 'fee-concessions', label: $localize`:@@nav.feeConcessions:Fee concessions`, icon: 'percent', route: '/fees/concessions', access: 'school-user', module: MODULE_CODES.fees, right: AccessRight.View },
      ]),
      group('accounting', $localize`:@@nav.group.accounting:Accounting`, 'calculator', [
        { id: 'chart-of-accounts', label: $localize`:@@nav.chartOfAccounts:Chart of accounts`, icon: 'list-tree', route: '/chart-of-accounts', access: 'school-user', module: MODULE_CODES.accounting, right: AccessRight.View },
        { id: 'journal-vouchers', label: $localize`:@@nav.journalVouchers:Journal vouchers`, icon: 'notebook-pen', route: '/journal-vouchers', access: 'school-user', module: MODULE_CODES.accounting, right: AccessRight.View },
        { id: 'bank-reconciliation', label: $localize`:@@nav.bankReconciliation:Bank reconciliation`, icon: 'landmark', route: '/bank-reconciliation', access: 'school-user', module: MODULE_CODES.accounting, right: AccessRight.View },
        { id: 'financial-reports', label: $localize`:@@nav.financialReports:Financial reports`, icon: 'chart-bar', route: '/financial-reports', access: 'school-user', module: MODULE_CODES.accounting, right: AccessRight.View },
        { id: 'posting-queue', label: $localize`:@@nav.postingQueue:Posting queue`, icon: 'list-ordered', route: '/posting-queue', access: 'school-user', module: MODULE_CODES.accounting, right: AccessRight.View },
      ]),
  ]),
  section('campus', $localize`:@@nav.area.campusCommunication:Campus & Communication`, [
      { id: 'calendar', label: $localize`:@@nav.calendar:School calendar`, icon: 'calendar', route: '/calendar', access: 'school-member', module: MODULE_CODES.academicSetup, right: AccessRight.View },
      { id: 'events', label: $localize`:@@nav.events:Events`, icon: 'star', route: '/events', access: 'school-user', module: MODULE_CODES.school, right: AccessRight.Create },
      { id: 'communication', label: $localize`:@@nav.communication:Communication`, icon: 'message-square', route: '/communication', access: 'school-user', module: MODULE_CODES.parentCommunication, right: AccessRight.View },
      { id: 'library', label: $localize`:@@nav.library:Library`, icon: 'library-big', route: '/library', access: 'school-user', module: MODULE_CODES.library, right: AccessRight.View },
      { id: 'inventory', label: $localize`:@@nav.inventory:Inventory`, icon: 'box', route: '/inventory', access: 'school-user', module: MODULE_CODES.inventory, right: AccessRight.View },
      { id: 'transport', label: $localize`:@@nav.transport:Transport`, icon: 'bus', route: '/transport', access: 'school-user', module: MODULE_CODES.transport, right: AccessRight.View },
      group('hostel', $localize`:@@nav.group.hostel:Hostel`, 'bed-double', [
        { id: 'hostel', label: $localize`:@@nav.hostel:Hostel`, icon: 'building', route: '/hostel', access: 'school-user', module: MODULE_CODES.hostel, right: AccessRight.View },
        { id: 'hostel-out-passes', label: $localize`:@@nav.hostelOutPasses:Hostel out-passes`, icon: 'send', route: '/hostel/out-passes', access: 'school-user', module: MODULE_CODES.hostel, right: AccessRight.View },
      ]),
  ]),
  section('administration', $localize`:@@nav.area.administration:Administration`, [
      group('access', $localize`:@@nav.group.access:Access`, 'shield-user', [
        { id: 'people', label: $localize`:@@nav.people:Users`, icon: 'user-round', route: '/people', access: 'school-user', module: MODULE_CODES.staff, right: AccessRight.View },
        { id: 'roles', label: $localize`:@@nav.roles:Roles`, icon: 'key-round', route: '/roles', access: 'school-user', module: MODULE_CODES.usersRoles, right: AccessRight.View },
      ]),
      group('integrations', $localize`:@@nav.group.integrations:Integrations`, 'plug', [
        { id: 'api-tokens', label: $localize`:@@nav.apiTokens:API tokens & MCP`, icon: 'plug-zap', route: '/settings/api-tokens', access: 'school-user', module: MODULE_CODES.usersRoles, right: AccessRight.View },
      ]),
      group('school-settings', $localize`:@@nav.group.schoolSettings:School settings`, 'settings-2', [
        { id: 'school-details', label: $localize`:@@nav.schoolDetails:School details`, icon: 'building-2', route: '/settings/school-details', access: 'school-user', module: MODULE_CODES.school, right: AccessRight.View },
        { id: 'branding', label: $localize`:@@nav.branding:Branding`, icon: 'palette', route: '/settings/branding', access: 'school-administrator' },
        { id: 'school-page', label: $localize`:@@nav.schoolPage:School page`, icon: 'panel-top', route: '/school-page', access: 'school-user', module: MODULE_CODES.school, right: AccessRight.View },
        { id: 'campuses', label: $localize`:@@nav.campuses:Campuses`, icon: 'map-pinned', route: '/campuses', access: 'school-user', module: MODULE_CODES.campus, right: AccessRight.View },
        { id: 'campus-codes', label: $localize`:@@nav.campusCodes:Campus codes`, icon: 'qr-code', route: '/settings/campus-codes', access: 'school-user', module: MODULE_CODES.campus, right: AccessRight.View },
      ]),
      group('governance', $localize`:@@nav.group.governance:Governance and system`, 'shield', [
        { id: 'data-locks', label: $localize`:@@nav.dataLocks:Period data locks`, icon: 'lock', route: '/data-locks', access: 'school-user', module: MODULE_CODES.dataLocks, right: AccessRight.View },
        { id: 'audit', label: $localize`:@@nav.audit:Change history`, icon: 'clipboard-list', route: '/audit', access: 'school-member', right: AccessRight.ViewHistory },
        { id: 'sync-conflicts', label: $localize`:@@nav.syncConflicts:Sync status & conflicts`, icon: 'refresh-cw', route: '/sync-conflicts', access: 'school-user', module: MODULE_CODES.offlineSync, right: AccessRight.View },
        { id: 'subscription', label: $localize`:@@nav.subscription:My subscription`, icon: 'layers', route: '/subscription', access: 'school-administrator' },
      ]),
  ]),
  section('master-tenants', $localize`:@@nav.area.masterTenants:Tenants`, [
      { id: 'schools', label: $localize`:@@nav.schools:Schools`, icon: 'layers-2', route: '/schools', access: 'master-administrator' },
      { id: 'school-requests', label: $localize`:@@nav.schoolRequests:School requests`, icon: 'inbox', route: '/school-requests', access: 'master-administrator' },
      { id: 'add-on-requests', label: $localize`:@@nav.addOnRequests:Add-on requests`, icon: 'package', route: '/add-on-requests', access: 'master-administrator' },
  ]),
  section('master-catalog', $localize`:@@nav.area.masterCatalog:Catalog & Regions`, [
      { id: 'modules', label: $localize`:@@nav.modules:Modules`, icon: 'blocks', route: '/modules', access: 'master-administrator' },
      { id: 'countries', label: $localize`:@@nav.countries:Countries and languages`, icon: 'globe', route: '/countries', access: 'master-administrator' },
      { id: 'country-packs', label: $localize`:@@nav.countryPacks:Country packs`, icon: 'archive', route: '/country-packs', access: 'master-administrator' },
  ]),
  section('master-billing', $localize`:@@nav.area.masterBilling:Billing`, [
      { id: 'pricing', label: $localize`:@@nav.pricing:Plans and prices`, icon: 'tag', route: '/pricing', access: 'master-administrator' },
      { id: 'invoices', label: $localize`:@@nav.invoices:Invoices`, icon: 'file-clock', route: '/invoices', access: 'master-administrator' },
  ]),
  section('master-tools', $localize`:@@nav.area.masterTools:Settings & Tools`, [{ id: 'ai-access', label: $localize`:@@nav.aiAccess:AI tool access`, icon: 'bot', route: '/settings/ai-access', access: 'master-administrator' }, { id: 'portal-branding', label: $localize`:@@nav.branding:Branding`, icon: 'image', route: '/settings/branding', access: 'master-administrator' }, { id: 'development-data', label: $localize`:@@nav.developmentData:Development data`, icon: 'wrench', route: '/development-data', access: 'master-administrator' }]),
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
  isParent = false,
  isStudent = false,
  isStaff = false
): readonly AppNavSection[] {
  const audience = { isAdministrator, isMaster, isParent, isStudent, isStaff };

  const allowed = (item: AppNavItem): boolean =>
    (item.module === undefined || enabledModules.has(item.module)) &&
    (item.alsoRequires ?? []).every((module) => enabledModules.has(module)) &&
    // An item that needs a right is hidden unless the caller can answer the question (fail closed).
    (item.right === undefined || (can !== undefined && can(item.module as ModuleCode | undefined, item.right))) &&
    isInAudience(item.access, audience);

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
