import { Routes } from '@angular/router';
import {
  administratorGuard,
  anyRightGuard,
  audienceGuard,
  authGuard,
  masterAdministratorGuard,
  moduleGuard,
  parentGuard,
  studentGuard,
  rightsGuard,
  signedInGuard,
} from './core/auth/auth.guards';
import { AccessRight } from './web-api-client';
import { MODULE_CODES } from './core/modules/modules.service';
import { unsavedChangesGuard } from './shared/components/entity-form/unsaved-changes.guard';
import { publicSiteMatchGuard } from './features/public-site/public-site.guard';

export const routes: Routes = [
  {
    path: 'login',
    title: $localize`:@@login.pageTitle:Sign in`,
    loadComponent: () =>
      import('./features/auth/login.page').then((m) => m.LoginPage),
  },
  {
    path: 'forgot-password',
    title: $localize`:@@forgotPassword.pageTitle:Forgot your password`,
    loadComponent: () =>
      import('./features/auth/forgot-password.page').then((m) => m.ForgotPasswordPage),
  },
  {
    path: 'reset-password',
    title: $localize`:@@resetPassword.pageTitle:Choose a new password`,
    loadComponent: () =>
      import('./features/auth/reset-password.page').then((m) => m.ResetPasswordPage),
  },
  {
    path: 'register-school',
    title: $localize`:@@registerSchool.pageTitle:Register your school`,
    loadComponent: () =>
      import('./features/school-requests/register-school.page').then(
        (m) => m.RegisterSchoolPage,
      ),
  },
  {
    path: 'request-school',
    title: $localize`:@@requestSchool.pageTitle:Request a school`,
    loadComponent: () =>
      import('./features/school-requests/request-school.page').then(
        (m) => m.RequestSchoolPage,
      ),
  },
  {
    path: 'change-password',
    title: $localize`:@@changePassword.pageTitle:Choose your password`,
    canActivate: [signedInGuard],
    loadComponent: () =>
      import('./features/account/change-password.page').then(
        (m) => m.ChangePasswordPage,
      ),
  },
  {
    // The root address: a visitor sees the school's public microsite, a signed-in user the app below (EDP-73).
    path: '',
    pathMatch: 'full',
    canMatch: [publicSiteMatchGuard],
    loadComponent: () =>
      import('./features/public-site/public-site.page').then((m) => m.PublicSitePage),
  },
  {
    path: '',
    // A screen without its own title shows this one, never the title of the screen left behind.
    title: $localize`:@@app.pageTitle:Education Portal`,
    loadComponent: () =>
      import('./shared/components/app-layout/app-layout.component').then(
        (m) => m.AppLayoutComponent,
      ),
    canActivate: [authGuard],
    canActivateChild: [audienceGuard],
    children: [
      {
        path: '',
        pathMatch: 'full',
        title: $localize`:@@nav.dashboard:Dashboard`,
        loadComponent: () =>
          import('./features/home/home.page').then((m) => m.HomePage),
      },
      {
        // Where a guard sends a user it refuses (EDP-7): a clear message instead of a blank or silent redirect.
        path: 'access-denied',
        title: $localize`:@@accessDenied.pageTitle:Access not available`,
        loadComponent: () =>
          import('./features/access-denied/access-denied.page').then(
            (m) => m.AccessDeniedPage,
          ),
      },
      {
        path: 'settings/branding',
        canActivate: [administratorGuard],
        loadComponent: () =>
          import('./features/branding/branding-settings.page').then(
            (m) => m.BrandingSettingsPage,
          ),
      },
      {
        path: 'settings/api-tokens',
        canActivate: [anyRightGuard(AccessRight.View)],
        loadComponent: () =>
          import('./features/access-tokens/access-tokens.page').then(
            (m) => m.AccessTokensPage,
          ),
      },
      {
        path: 'settings/api-tokens/new',
        canActivate: [anyRightGuard(AccessRight.View)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () =>
          import('./features/access-tokens/access-token-form.page').then(
            (m) => m.AccessTokenFormPage,
          ),
      },
      {
        path: 'settings/ai-access',
        canActivate: [masterAdministratorGuard],
        loadComponent: () =>
          import('./features/mcp-access/mcp-access.page').then(
            (m) => m.McpAccessPage,
          ),
      },
      {
        path: 'settings/campus-codes',
        canActivate: [moduleGuard(MODULE_CODES.campus), rightsGuard(MODULE_CODES.campus, AccessRight.View)],
        loadComponent: () =>
          import('./features/settings/campus-codes.page').then(
            (m) => m.CampusCodesPage,
          ),
      },
      {
        path: 'campuses',
        canActivate: [moduleGuard(MODULE_CODES.campus), rightsGuard(MODULE_CODES.campus, AccessRight.View)],
        loadComponent: () =>
          import('./features/campuses/campuses.page').then(
            (m) => m.CampusesPage,
          ),
      },
      {
        // Adding a campus has its own page (like roles and people, ADR-024); it comes before any campus id route.
        path: 'campuses/new',
        canActivate: [moduleGuard(MODULE_CODES.campus), rightsGuard(MODULE_CODES.campus, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () =>
          import('./features/campuses/campus-page.component').then(
            (m) => m.CampusPageComponent,
          ),
      },
      {
        path: 'campuses/:campusId/edit',
        canActivate: [moduleGuard(MODULE_CODES.campus), rightsGuard(MODULE_CODES.campus, AccessRight.Edit)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () =>
          import('./features/campuses/campus-page.component').then(
            (m) => m.CampusPageComponent,
          ),
      },
      {
        path: 'subscription',
        canActivate: [administratorGuard],
        loadComponent: () =>
          import('./features/subscription/my-subscription.page').then(
            (m) => m.MySubscriptionPage,
          ),
      },
      {
        path: 'schools',
        canActivate: [masterAdministratorGuard],
        loadComponent: () =>
          import('./features/schools/schools.page').then((m) => m.SchoolsPage),
      },
      {
        // Before the school id route, which would match `new`.
        path: 'schools/new',
        canActivate: [masterAdministratorGuard],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () =>
          import('./features/schools/school-form.page').then(
            (m) => m.SchoolFormPage,
          ),
      },
      {
        path: 'schools/:schoolId',
        canActivate: [masterAdministratorGuard],
        loadComponent: () =>
          import('./features/schools/school-edit.page').then(
            (m) => m.SchoolEditPage,
          ),
      },
      {
        path: 'schools/:schoolId/branding',
        canActivate: [masterAdministratorGuard],
        loadComponent: () =>
          import('./features/schools/school-branding.page').then(
            (m) => m.SchoolBrandingPage,
          ),
      },
      {
        path: 'add-on-requests',
        canActivate: [masterAdministratorGuard],
        loadComponent: () =>
          import('./features/add-on-requests/add-on-requests.page').then(
            (m) => m.AddOnRequestsPage,
          ),
      },
      {
        path: 'development-data',
        canActivate: [masterAdministratorGuard],
        loadComponent: () =>
          import('./features/development-data/development-data.page').then(
            (m) => m.DevelopmentDataPage,
          ),
      },
      {
        path: 'countries',
        canActivate: [masterAdministratorGuard],
        loadComponent: () =>
          import('./features/countries/countries.page').then(
            (m) => m.CountriesPage,
          ),
      },
      {
        path: 'countries/new',
        canActivate: [masterAdministratorGuard],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () =>
          import('./features/countries/country-form.page').then(
            (m) => m.CountryFormPage,
          ),
      },
      {
        path: 'countries/:countryId/edit',
        canActivate: [masterAdministratorGuard],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () =>
          import('./features/countries/country-form.page').then(
            (m) => m.CountryFormPage,
          ),
      },
      {
        path: 'country-packs',
        canActivate: [masterAdministratorGuard],
        loadComponent: () =>
          import('./features/country-packs/country-packs.page').then(
            (m) => m.CountryPacksPage,
          ),
      },
      {
        path: 'country-packs/:code/:version',
        canActivate: [masterAdministratorGuard],
        loadComponent: () =>
          import('./features/country-packs/country-pack-detail.page').then(
            (m) => m.CountryPackDetailPage,
          ),
      },
      {
        path: 'modules',
        canActivate: [masterAdministratorGuard],
        loadComponent: () =>
          import('./features/modules/modules.page').then((m) => m.ModulesPage),
      },
      {
        path: 'exit-clearances',
        canActivate: [
          moduleGuard(MODULE_CODES.hrPayroll),
          rightsGuard(MODULE_CODES.hrPayroll, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/exit-clearances/exit-clearances.page').then(
            (m) => m.ExitClearancesPage,
          ),
      },
      {
        path: 'payroll-runs',
        canActivate: [
          moduleGuard(MODULE_CODES.hrPayroll),
          rightsGuard(MODULE_CODES.hrPayroll, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/payroll-runs/payroll-runs.page').then(
            (m) => m.PayrollRunsPage,
          ),
      },
      {
        path: 'payroll-runs/:id',
        canActivate: [moduleGuard(MODULE_CODES.hrPayroll), rightsGuard(MODULE_CODES.hrPayroll, AccessRight.View)],
        loadComponent: () => import('./features/payroll-runs/payroll-run.page').then((m) => m.PayrollRunPage),
      },
      {
        // The list is open to the Staff View right (HR Manager); adding and changing a person stay administrator-only.
        path: 'people',
        canActivate: [moduleGuard(MODULE_CODES.staff), rightsGuard(MODULE_CODES.staff, AccessRight.View)],
        loadComponent: () =>
          import('./features/people/people.page').then((m) => m.PeoplePage),
      },
      {
        // Only a school administrator adds a user, as the server asks.
        path: 'people/new',
        canActivate: [moduleGuard(MODULE_CODES.staff), administratorGuard],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/people/person-page.component').then((m) => m.PersonPageComponent),
      },
      {
        // Also where an identity number is verified or revealed, with rights of their own, so View opens it (EDP-27).
        path: 'people/:id',
        canActivate: [moduleGuard(MODULE_CODES.staff), rightsGuard(MODULE_CODES.staff, AccessRight.View)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () =>
          import('./features/people/person-page.component').then(
            (m) => m.PersonPageComponent,
          ),
      },
      {
        // The list is open to the Users & Roles View right; adding and changing a role stay administrator-only.
        path: 'roles',
        canActivate: [moduleGuard(MODULE_CODES.usersRoles), rightsGuard(MODULE_CODES.usersRoles, AccessRight.View)],
        loadComponent: () =>
          import('./features/roles/roles.page').then((m) => m.RolesPage),
      },
      {
        // Adding a role has its own page, not a dialog (requested). It comes before the role id route, which would match `new`.
        path: 'roles/new',
        canActivate: [moduleGuard(MODULE_CODES.usersRoles), rightsGuard(MODULE_CODES.usersRoles, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () =>
          import('./features/roles/role-page.component').then(
            (m) => m.RolePageComponent,
          ),
      },
      {
        // Changing a role has its own page too (its rights grid is too large for a dialog, ADR-024).
        path: 'roles/:id',
        canActivate: [moduleGuard(MODULE_CODES.usersRoles), rightsGuard(MODULE_CODES.usersRoles, AccessRight.Edit)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () =>
          import('./features/roles/role-page.component').then(
            (m) => m.RolePageComponent,
          ),
      },
      {
        path: 'admissions',
        canActivate: [
          moduleGuard(MODULE_CODES.admissions),
          rightsGuard(MODULE_CODES.admissions, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/admissions/admissions.page').then(
            (m) => m.AdmissionsPage,
          ),
      },
      {
        path: 'admissions/new',
        canActivate: [moduleGuard(MODULE_CODES.admissions), rightsGuard(MODULE_CODES.admissions, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/admissions/record-enquiry.page').then((m) => m.RecordEnquiryPage),
      },
      {
        path: 'admissions/:id/enrol',
        canActivate: [moduleGuard(MODULE_CODES.admissions), rightsGuard(MODULE_CODES.admissions, AccessRight.Approve)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/admissions/enrol-enquiry.page').then((m) => m.EnrolEnquiryPage),
      },
      {
        path: 'admissions/:id',
        canActivate: [
          moduleGuard(MODULE_CODES.admissions),
          rightsGuard(MODULE_CODES.admissions, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/admissions/enquiry-profile.page').then(
            (m) => m.EnquiryProfilePage,
          ),
      },
      {
        path: 'admission-documents',
        canActivate: [
          moduleGuard(MODULE_CODES.admissions),
          rightsGuard(MODULE_CODES.admissions, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/admissions/document-checklist/document-checklist.page').then(
            (m) => m.DocumentChecklistPage,
          ),
      },
      {
        path: 'data-locks',
        canActivate: [
          moduleGuard(MODULE_CODES.dataLocks),
          rightsGuard(MODULE_CODES.dataLocks, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/data-locks/data-locks.page').then(
            (m) => m.DataLocksPage,
          ),
      },
      {
        path: 'sync-conflicts',
        canActivate: [
          moduleGuard(MODULE_CODES.offlineSync),
          rightsGuard(MODULE_CODES.offlineSync, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/sync-conflicts/sync-conflicts.page').then(
            (m) => m.SyncConflictsPage,
          ),
      },
      {
        path: 'chart-of-accounts',
        canActivate: [
          moduleGuard(MODULE_CODES.accounting),
          rightsGuard(MODULE_CODES.accounting, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/accounting/chart-of-accounts.page').then(
            (m) => m.ChartOfAccountsPage,
          ),
      },
      {
        path: 'journal-vouchers',
        canActivate: [
          moduleGuard(MODULE_CODES.accounting),
          rightsGuard(MODULE_CODES.accounting, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/accounting/vouchers.page').then(
            (m) => m.VouchersPage,
          ),
      },
      {
        path: 'journal-vouchers/new',
        canActivate: [moduleGuard(MODULE_CODES.accounting), rightsGuard(MODULE_CODES.accounting, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/accounting/voucher-form.page').then((m) => m.VoucherFormPage),
      },
      {
        path: 'bank-reconciliation',
        canActivate: [
          moduleGuard(MODULE_CODES.accounting),
          rightsGuard(MODULE_CODES.accounting, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/accounting/bank-reconciliation.page').then(
            (m) => m.BankReconciliationPage,
          ),
      },
      {
        path: 'financial-reports',
        canActivate: [
          moduleGuard(MODULE_CODES.accounting),
          rightsGuard(MODULE_CODES.accounting, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/accounting/financial-reports.page').then(
            (m) => m.FinancialReportsPage,
          ),
      },
      {
        path: 'posting-queue',
        canActivate: [
          moduleGuard(MODULE_CODES.accounting),
          rightsGuard(MODULE_CODES.accounting, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/accounting/posting-queue.page').then(
            (m) => m.PostingQueuePage,
          ),
      },
      {
        path: 'fees/heads',
        canActivate: [moduleGuard(MODULE_CODES.fees), rightsGuard(MODULE_CODES.fees, AccessRight.View)],
        loadComponent: () => import('./features/fees/fee-heads.page').then((m) => m.FeeHeadsPage),
      },
      {
        path: 'fees/concessions',
        canActivate: [moduleGuard(MODULE_CODES.fees), rightsGuard(MODULE_CODES.fees, AccessRight.View)],
        loadComponent: () => import('./features/fees/fee-concessions.page').then((m) => m.FeeConcessionsPage),
      },
      {
        path: 'fees/concessions/new',
        canActivate: [moduleGuard(MODULE_CODES.fees), rightsGuard(MODULE_CODES.fees, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/fees/fee-concession-form.page').then((m) => m.FeeConcessionFormPage),
      },
      {
        path: 'fees/receipts',
        canActivate: [moduleGuard(MODULE_CODES.fees), rightsGuard(MODULE_CODES.fees, AccessRight.View)],
        loadComponent: () => import('./features/fees/fee-receipts.page').then((m) => m.FeeReceiptsPage),
      },
      {
        path: 'fees/aging',
        canActivate: [moduleGuard(MODULE_CODES.fees), rightsGuard(MODULE_CODES.fees, AccessRight.View)],
        loadComponent: () => import('./features/fees/fee-aging.page').then((m) => m.FeeAgingPage),
      },
      {
        path: 'fees/aging/students/:studentId',
        canActivate: [moduleGuard(MODULE_CODES.fees), rightsGuard(MODULE_CODES.fees, AccessRight.View)],
        loadComponent: () => import('./features/fees/fee-student-ledger.page').then((m) => m.FeeStudentLedgerPage),
      },
      {
        path: 'fees/counter',
        canActivate: [moduleGuard(MODULE_CODES.fees), rightsGuard(MODULE_CODES.fees, AccessRight.Create)],
        loadComponent: () => import('./features/fees/fee-counter.page').then((m) => m.FeeCounterPage),
      },
      {
        path: 'fees/schedules',
        canActivate: [moduleGuard(MODULE_CODES.fees), rightsGuard(MODULE_CODES.fees, AccessRight.View)],
        loadComponent: () => import('./features/fees/fee-schedules.page').then((m) => m.FeeSchedulesPage),
      },
      {
        path: 'fees/schedules/new',
        canActivate: [moduleGuard(MODULE_CODES.fees), rightsGuard(MODULE_CODES.fees, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/fees/fee-schedule-form.page').then((m) => m.FeeScheduleFormPage),
      },
      {
        path: 'fees/schedules/:scheduleId/edit',
        canActivate: [moduleGuard(MODULE_CODES.fees), rightsGuard(MODULE_CODES.fees, AccessRight.Edit)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/fees/fee-schedule-form.page').then((m) => m.FeeScheduleFormPage),
      },
      {
        path: 'fees/invoices',
        canActivate: [moduleGuard(MODULE_CODES.fees), rightsGuard(MODULE_CODES.fees, AccessRight.View)],
        loadComponent: () => import('./features/fees/fee-invoices.page').then((m) => m.FeeInvoicesPage),
      },
      {
        path: 'staff-attendance',
        canActivate: [moduleGuard(MODULE_CODES.hrPayroll), rightsGuard(MODULE_CODES.hrPayroll, AccessRight.View)],
        loadComponent: () => import('./features/staff-attendance/staff-attendance.page').then((m) => m.StaffAttendancePage),
      },
      {
        path: 'staff-leave',
        canActivate: [moduleGuard(MODULE_CODES.hrPayroll), rightsGuard(MODULE_CODES.hrPayroll, AccessRight.View)],
        loadComponent: () => import('./features/staff-leave/staff-leave.page').then((m) => m.StaffLeavePage),
      },
      {
        path: 'employee-loans',
        canActivate: [moduleGuard(MODULE_CODES.hrPayroll), rightsGuard(MODULE_CODES.hrPayroll, AccessRight.View)],
        loadComponent: () => import('./features/employee-loans/employee-loans.page').then((m) => m.EmployeeLoansPage),
      },
      {
        path: 'my-borrowed-books',
        canActivate: [moduleGuard(MODULE_CODES.library)],
        loadComponent: () => import('./features/my-borrowed-books/my-borrowed-books.page').then((m) => m.MyBorrowedBooksPage),
      },
      {
        path: 'my-loans',
        canActivate: [moduleGuard(MODULE_CODES.hrPayroll)],
        loadComponent: () => import('./features/my-loans/my-loans.page').then((m) => m.MyLoansPage),
      },
      {
        path: 'my-payslips',
        canActivate: [moduleGuard(MODULE_CODES.hrPayroll)],
        loadComponent: () => import('./features/my-payslips/my-payslips.page').then((m) => m.MyPayslipsPage),
      },
      {
        path: 'staff-clearances',
        canActivate: [moduleGuard(MODULE_CODES.hrPayroll), rightsGuard(MODULE_CODES.hrPayroll, AccessRight.View)],
        loadComponent: () => import('./features/staff-clearances/staff-clearances.page').then((m) => m.StaffClearancesPage),
      },
      {
        path: 'inventory',
        canActivate: [moduleGuard(MODULE_CODES.inventory), rightsGuard(MODULE_CODES.inventory, AccessRight.View)],
        loadComponent: () => import('./features/inventory/inventory.page').then((m) => m.InventoryPage),
      },
      {
        path: 'inventory/new',
        canActivate: [moduleGuard(MODULE_CODES.inventory), rightsGuard(MODULE_CODES.inventory, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/inventory/asset-form.page').then((m) => m.AssetFormPage),
      },
      {
        path: 'inventory/:id',
        canActivate: [moduleGuard(MODULE_CODES.inventory), rightsGuard(MODULE_CODES.inventory, AccessRight.View)],
        loadComponent: () => import('./features/inventory/asset-profile.page').then((m) => m.AssetProfilePage),
      },
      {
        path: 'library/books/new',
        canActivate: [moduleGuard(MODULE_CODES.library), rightsGuard(MODULE_CODES.library, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/library/library-book-form.page').then((m) => m.LibraryBookFormPage),
      },
      {
        path: 'library',
        canActivate: [moduleGuard(MODULE_CODES.library), rightsGuard(MODULE_CODES.library, AccessRight.View)],
        loadComponent: () => import('./features/library/library.page').then((m) => m.LibraryPage),
      },
      {
        path: 'transport',
        canActivate: [moduleGuard(MODULE_CODES.transport), rightsGuard(MODULE_CODES.transport, AccessRight.View)],
        loadComponent: () => import('./features/transport/transport.page').then((m) => m.TransportPage),
      },
      {
        path: 'hostel',
        canActivate: [moduleGuard(MODULE_CODES.hostel), rightsGuard(MODULE_CODES.hostel, AccessRight.View)],
        loadComponent: () => import('./features/hostel/hostel.page').then((m) => m.HostelPage),
      },
      {
        path: 'hostel/out-passes',
        canActivate: [moduleGuard(MODULE_CODES.hostel), rightsGuard(MODULE_CODES.hostel, AccessRight.View)],
        loadComponent: () => import('./features/hostel/hostel-out-passes.page').then((m) => m.HostelOutPassesPage),
      },
      {
        path: 'transport/vehicles/new',
        canActivate: [moduleGuard(MODULE_CODES.transport), rightsGuard(MODULE_CODES.transport, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/transport/vehicle-form.page').then((m) => m.VehicleFormPage),
      },
      {
        path: 'transport/vehicles/:vehicleId/edit',
        canActivate: [moduleGuard(MODULE_CODES.transport), rightsGuard(MODULE_CODES.transport, AccessRight.Edit)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/transport/vehicle-form.page').then((m) => m.VehicleFormPage),
      },
      {
        path: 'transport/routes/:routeId',
        canActivate: [moduleGuard(MODULE_CODES.transport), rightsGuard(MODULE_CODES.transport, AccessRight.View)],
        loadComponent: () => import('./features/transport/transport-route.page').then((m) => m.TransportRoutePage),
      },
      {
        path: 'academic-calendar',
        canActivate: [
          rightsGuard(MODULE_CODES.academicSetup, AccessRight.View),
          moduleGuard(MODULE_CODES.academicSetup),
        ],
        loadComponent: () =>
          import('./features/academic-calendar/academic-calendar.page').then(
            (m) => m.AcademicCalendarPage,
          ),
      },
      {
        path: 'academic-calendar/holidays/new',
        canActivate: [moduleGuard(MODULE_CODES.academicSetup), rightsGuard(MODULE_CODES.academicSetup, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/academic-calendar/holiday-form.page').then((m) => m.HolidayFormPage),
      },
      {
        path: 'academic-calendar/holidays/:entryId/edit',
        canActivate: [moduleGuard(MODULE_CODES.academicSetup), rightsGuard(MODULE_CODES.academicSetup, AccessRight.Edit)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/academic-calendar/holiday-form.page').then((m) => m.HolidayFormPage),
      },
      {
        path: 'academic-calendar/events/new',
        canActivate: [moduleGuard(MODULE_CODES.academicSetup), rightsGuard(MODULE_CODES.academicSetup, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/academic-calendar/calendar-event-form.page').then((m) => m.CalendarEventFormPage),
      },
      {
        path: 'academic-calendar/events/:entryId/edit',
        canActivate: [moduleGuard(MODULE_CODES.academicSetup), rightsGuard(MODULE_CODES.academicSetup, AccessRight.Edit)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/academic-calendar/calendar-event-form.page').then((m) => m.CalendarEventFormPage),
      },
      {
        path: 'settings/school-details',
        canActivate: [moduleGuard(MODULE_CODES.school), rightsGuard(MODULE_CODES.school, AccessRight.View)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () =>
          import('./features/school-details/school-details.page').then(
            (m) => m.SchoolDetailsPage,
          ),
      },
      {
        path: 'students',
        canActivate: [
          moduleGuard(MODULE_CODES.students),
          rightsGuard(MODULE_CODES.students, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/student-directory/student-directory.page').then(
            (m) => m.StudentDirectoryPage,
          ),
      },
      {
        path: 'students/:id',
        canActivate: [
          moduleGuard(MODULE_CODES.students),
          rightsGuard(MODULE_CODES.students, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/student-profile/student-profile.page').then(
            (m) => m.StudentProfilePage,
          ),
      },
      {
        path: 'students/:id/edit',
        canActivate: [moduleGuard(MODULE_CODES.students), rightsGuard(MODULE_CODES.students, AccessRight.Edit)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/student-directory/student-profile-edit/student-profile-edit.page').then((m) => m.StudentProfileEditPage),
      },
      {
        path: 'households',
        canActivate: [
          moduleGuard(MODULE_CODES.students),
          rightsGuard(MODULE_CODES.students, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/households/households.page').then(
            (m) => m.HouseholdsPage,
          ),
      },
      {
        path: 'households/:id',
        canActivate: [
          moduleGuard(MODULE_CODES.students),
          rightsGuard(MODULE_CODES.students, AccessRight.View),
        ],
        loadComponent: () =>
          import('./features/households/household-profile.page').then(
            (m) => m.HouseholdProfilePage,
          ),
      },
      {
        path: 'staff',
        canActivate: [moduleGuard(MODULE_CODES.hrPayroll), rightsGuard(MODULE_CODES.hrPayroll, AccessRight.View)],
        loadComponent: () => import('./features/staff/staff-directory.page').then((m) => m.StaffDirectoryPage),
      },
      {
        path: 'staff/onboard',
        canActivate: [moduleGuard(MODULE_CODES.hrPayroll), rightsGuard(MODULE_CODES.hrPayroll, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/staff/staff-onboarding.page').then((m) => m.StaffOnboardingPage),
      },
      {
        path: 'staff/:id/edit',
        canActivate: [moduleGuard(MODULE_CODES.hrPayroll), rightsGuard(MODULE_CODES.hrPayroll, AccessRight.Edit)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/staff/staff-edit.page').then((m) => m.StaffEditPage),
      },
      {
        path: 'staff/:id',
        canActivate: [moduleGuard(MODULE_CODES.hrPayroll), rightsGuard(MODULE_CODES.hrPayroll, AccessRight.View)],
        loadComponent: () => import('./features/staff/staff-profile.page').then((m) => m.StaffProfilePage),
      },
      {
        path: 'class-offerings',
        canActivate: [moduleGuard(MODULE_CODES.school), rightsGuard(MODULE_CODES.school, AccessRight.View)],
        loadComponent: () =>
          import('./features/class-offerings/class-offerings.page').then(
            (m) => m.ClassOfferingsPage,
          ),
      },
      {
        path: 'class-offerings/new',
        canActivate: [moduleGuard(MODULE_CODES.school), rightsGuard(MODULE_CODES.school, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/class-offerings/class-offering-form.page').then((m) => m.ClassOfferingFormPage),
      },
      {
        path: 'class-offerings/:offeringId/edit',
        canActivate: [moduleGuard(MODULE_CODES.school), rightsGuard(MODULE_CODES.school, AccessRight.Edit)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/class-offerings/class-offering-form.page').then((m) => m.ClassOfferingFormPage),
      },
      {
        path: 'school-page',
        canActivate: [moduleGuard(MODULE_CODES.school), rightsGuard(MODULE_CODES.school, AccessRight.View)],
        loadComponent: () =>
          import('./features/school-page/school-page.page').then(
            (m) => m.SchoolPagePage,
          ),
      },
      {
        path: 'school-page/edit',
        canActivate: [moduleGuard(MODULE_CODES.school), rightsGuard(MODULE_CODES.school, AccessRight.Edit)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/school-page/school-profile-form.page').then((m) => m.SchoolProfileFormPage),
      },
      {
        path: 'academics',
        canActivate: [
          rightsGuard(MODULE_CODES.academicSetup, AccessRight.View),
          moduleGuard(MODULE_CODES.academicSetup),
        ],
        loadComponent: () =>
          import('./features/academics/academics.page').then(
            (m) => m.AcademicsPage,
          ),
      },
      {
        path: 'clubs',
        canActivate: [
          rightsGuard(MODULE_CODES.academicSetup, AccessRight.View),
          moduleGuard(MODULE_CODES.academicSetup),
          moduleGuard(MODULE_CODES.clubs),
        ],
        loadComponent: () =>
          import('./features/clubs/clubs.page').then((m) => m.ClubsPage),
      },
      {
        path: 'clubs/join-requests',
        canActivate: [
          rightsGuard(MODULE_CODES.academicSetup, AccessRight.View),
          moduleGuard(MODULE_CODES.academicSetup),
          moduleGuard(MODULE_CODES.clubs),
        ],
        loadComponent: () =>
          import('./features/club-join-requests/club-join-requests.page').then(
            (m) => m.ClubJoinRequestsPage,
          ),
      },
      {
        path: 'clubs/new',
        canActivate: [
          rightsGuard(MODULE_CODES.academicSetup, AccessRight.Create),
          moduleGuard(MODULE_CODES.academicSetup),
          moduleGuard(MODULE_CODES.clubs),
        ],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/clubs/club-form.page').then((m) => m.ClubFormPage),
      },
      {
        path: 'clubs/:id/edit',
        canActivate: [
          rightsGuard(MODULE_CODES.academicSetup, AccessRight.Edit),
          moduleGuard(MODULE_CODES.academicSetup),
          moduleGuard(MODULE_CODES.clubs),
        ],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/clubs/club-form.page').then((m) => m.ClubFormPage),
      },
      {
        path: 'clubs/:id',
        canActivate: [
          rightsGuard(MODULE_CODES.academicSetup, AccessRight.View),
          moduleGuard(MODULE_CODES.academicSetup),
          moduleGuard(MODULE_CODES.clubs),
        ],
        loadComponent: () =>
          import('./features/clubs/club-profile.page').then((m) => m.ClubProfilePage),
      },
      {
        path: 'homerooms',
        canActivate: [
          rightsGuard(MODULE_CODES.academicSetup, AccessRight.Edit),
          moduleGuard(MODULE_CODES.academicSetup),
        ],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () =>
          import('./features/homerooms/homerooms.page').then((m) => m.HomeroomsPage),
      },
      {
        path: 'student-admissions',
        canActivate: [moduleGuard(MODULE_CODES.students), rightsGuard(MODULE_CODES.students, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () =>
          import('./features/academics/student-admission.page').then(
            (m) => m.StudentAdmissionPage,
          ),
      },
      {
        path: 'student-import',
        canActivate: [
          rightsGuard(MODULE_CODES.students, AccessRight.Create),
          moduleGuard(MODULE_CODES.students),
        ],
        loadComponent: () =>
          import('./features/student-import/student-import.page').then(
            (m) => m.StudentImportPage,
          ),
      },
      {
        path: 'student-import/history',
        canActivate: [
          rightsGuard(MODULE_CODES.students, AccessRight.View),
          moduleGuard(MODULE_CODES.students),
        ],
        loadComponent: () =>
          import('./features/student-import/student-import-history.page').then(
            (m) => m.StudentImportHistoryPage,
          ),
      },
      {
        path: 'exams',
        canActivate: [
          rightsGuard(MODULE_CODES.exams, AccessRight.View),
          moduleGuard(MODULE_CODES.exams),
        ],
        loadComponent: () =>
          import('./features/exams/exams.page').then((m) => m.ExamsPage),
      },
      {
        path: 'exams/grading-scales/new',
        canActivate: [moduleGuard(MODULE_CODES.exams), rightsGuard(MODULE_CODES.exams, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/exams/grading-scale-form.page').then((m) => m.GradingScaleFormPage),
      },
      {
        path: 'year-end-promotions',
        canActivate: [
          rightsGuard(MODULE_CODES.exams, AccessRight.Approve),
          moduleGuard(MODULE_CODES.exams),
        ],
        loadComponent: () =>
          import('./features/year-end-promotions/year-end-promotions.page').then(
            (m) => m.YearEndPromotionsPage,
          ),
      },
      {
        path: 'mark-sheets',
        canActivate: [
          rightsGuard(MODULE_CODES.exams, AccessRight.View),
          moduleGuard(MODULE_CODES.exams),
        ],
        loadComponent: () =>
          import('./features/mark-sheets/mark-sheets.page').then((m) => m.MarkSheetsPage),
      },
      {
        path: 'exam-terms',
        canActivate: [
          rightsGuard(MODULE_CODES.exams, AccessRight.View),
          moduleGuard(MODULE_CODES.exams),
        ],
        loadComponent: () =>
          import('./features/exam-terms/exam-terms.page').then((m) => m.ExamTermsPage),
      },
      {
        path: 'exam-terms/:termId',
        canActivate: [
          rightsGuard(MODULE_CODES.exams, AccessRight.View),
          moduleGuard(MODULE_CODES.exams),
        ],
        loadComponent: () =>
          import('./features/exam-terms/exam-term-detail.page').then((m) => m.ExamTermDetailPage),
      },
      {
        path: 'exam-terms/:termId/results',
        canActivate: [
          rightsGuard(MODULE_CODES.exams, AccessRight.View),
          moduleGuard(MODULE_CODES.exams),
        ],
        loadComponent: () =>
          import('./features/exam-terms/exam-results.page').then((m) => m.ExamResultsPage),
      },
      {
        path: 'exam-terms/:termId/mark-sheets/:paperId',
        canActivate: [
          rightsGuard(MODULE_CODES.exams, AccessRight.View),
          moduleGuard(MODULE_CODES.exams),
        ],
        loadComponent: () =>
          import('./features/exam-terms/mark-sheet.page').then((m) => m.MarkSheetPage),
      },
      {
        path: 'exam-reports',
        canActivate: [
          rightsGuard(MODULE_CODES.exams, AccessRight.View),
          moduleGuard(MODULE_CODES.exams),
        ],
        loadComponent: () =>
          import('./features/exam-reports/exam-reports.page').then((m) => m.ExamReportsPage),
      },
      {
        path: 'attendance',
        canActivate: [rightsGuard(MODULE_CODES.attendance, AccessRight.View), moduleGuard(MODULE_CODES.attendance)],
        loadComponent: () => import('./features/attendance/attendance-register.page').then((m) => m.AttendanceRegisterPage),
      },
      {
        path: 'attendance/corrections',
        canActivate: [rightsGuard(MODULE_CODES.attendance, AccessRight.View), moduleGuard(MODULE_CODES.attendance)],
        loadComponent: () => import('./features/attendance/attendance-corrections.page').then((m) => m.AttendanceCorrectionsPage),
      },
      {
        path: 'homework',
        canActivate: [rightsGuard(MODULE_CODES.lms, AccessRight.View), moduleGuard(MODULE_CODES.lms)],
        loadComponent: () => import('./features/homework/homework-assignments.page').then((m) => m.HomeworkAssignmentsPage),
      },
      {
        path: 'homework/new',
        canActivate: [moduleGuard(MODULE_CODES.lms), rightsGuard(MODULE_CODES.lms, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/homework/homework-publish.page').then((m) => m.HomeworkPublishPage),
      },
      {
        path: 'timetable',
        canActivate: [
          rightsGuard(MODULE_CODES.timetable, AccessRight.View),
          moduleGuard(MODULE_CODES.timetable),
        ],
        loadComponent: () =>
          import('./features/timetable/timetable.page').then(
            (m) => m.TimetablePage,
          ),
      },
      {
        path: 'timetable/lessons/new',
        canActivate: [moduleGuard(MODULE_CODES.timetable), rightsGuard(MODULE_CODES.timetable, AccessRight.Create)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/timetable/lesson-form.page').then((m) => m.LessonFormPage),
      },
      {
        path: 'timetable/lessons/:slotId/edit',
        canActivate: [moduleGuard(MODULE_CODES.timetable), rightsGuard(MODULE_CODES.timetable, AccessRight.Edit)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/timetable/lesson-form.page').then((m) => m.LessonFormPage),
      },
      {
        path: 'timetable/substitutes',
        canActivate: [
          rightsGuard(MODULE_CODES.timetable, AccessRight.View),
          moduleGuard(MODULE_CODES.timetable),
        ],
        loadComponent: () =>
          import('./features/substitutes/substitutes.page').then(
            (m) => m.SubstitutesPage,
          ),
      },
      {
        // The teacher's own day (EDP-18): only the signed-in teacher's lessons, so it needs the timetable right, not the admin one.
        path: 'my-teaching-day',
        canActivate: [
          rightsGuard(MODULE_CODES.timetable, AccessRight.View),
          moduleGuard(MODULE_CODES.timetable),
        ],
        loadComponent: () =>
          import('./features/my-teaching-day/my-teaching-day.page').then(
            (m) => m.MyTeachingDayPage,
          ),
      },
      {
        // The student's own day (EDP-64): the lessons of the classes the student is enrolled in.
        path: 'my-student-day',
        canActivate: [
          studentGuard,
          rightsGuard(MODULE_CODES.timetable, AccessRight.View),
          moduleGuard(MODULE_CODES.timetable),
        ],
        loadComponent: () =>
          import('./features/my-student-day/my-student-day.page').then(
            (m) => m.MyStudentDayPage,
          ),
      },
      {
        path: 'events',
        canActivate: [moduleGuard(MODULE_CODES.school), rightsGuard(MODULE_CODES.school, AccessRight.Create)],
        loadComponent: () =>
          import('./features/school-events/school-events.page').then(
            (m) => m.SchoolEventsPage,
          ),
      },
      {
        path: 'student-leave',
        canActivate: [rightsGuard(MODULE_CODES.parentCommunication, AccessRight.View), moduleGuard(MODULE_CODES.parentCommunication)],
        loadComponent: () => import('./features/student-leave-approval/student-leave-approval.page').then((m) => m.StudentLeaveApprovalPage),
      },
      {
        path: 'communication',
        canActivate: [rightsGuard(MODULE_CODES.parentCommunication, AccessRight.View), moduleGuard(MODULE_CODES.parentCommunication)],
        loadComponent: () => import('./features/communication/communication.page').then((m) => m.CommunicationPage),
      },
      {
        path: 'communication/new',
        canActivate: [rightsGuard(MODULE_CODES.parentCommunication, AccessRight.Create), moduleGuard(MODULE_CODES.parentCommunication)],
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () => import('./features/communication/broadcast-form.page').then((m) => m.BroadcastFormPage),
      },
      {
        path: 'school-requests',
        canActivate: [masterAdministratorGuard],
        loadComponent: () =>
          import('./features/school-requests/school-requests-queue.page').then(
            (m) => m.SchoolRequestsQueuePage,
          ),
      },
      {
        path: 'pricing',
        canActivate: [masterAdministratorGuard],
        loadComponent: () =>
          import('./features/pricing/pricing.page').then((m) => m.PricingPage),
      },
      {
        path: 'invoices',
        canActivate: [masterAdministratorGuard],
        loadComponent: () =>
          import('./features/invoices/invoices.page').then(
            (m) => m.InvoicesPage,
          ),
      },
      {
        path: 'audit',
        canActivate: [anyRightGuard(AccessRight.ViewHistory)],
        loadComponent: () =>
          import('./features/audit/audit.page').then((m) => m.AuditPage),
      },
      {
        // The full-screen month calendar (R5.1): the school's holidays, events and school events for users with the Academic setup View right, as the server asks.
        path: 'calendar',
        canActivate: [
          rightsGuard(MODULE_CODES.academicSetup, AccessRight.View),
          moduleGuard(MODULE_CODES.academicSetup),
        ],
        loadComponent: () =>
          import('./features/calendar/calendar-month.page').then(
            (m) => m.CalendarMonthPage,
          ),
      },
      {
        path: 'my-clubs',
        canActivate: [
          studentGuard,
          rightsGuard(MODULE_CODES.clubs, AccessRight.View),
          moduleGuard(MODULE_CODES.clubs),
        ],
        loadComponent: () =>
          import('./features/student-clubs/student-clubs.page').then(
            (m) => m.StudentClubsPage,
          ),
      },
      {
        path: 'my-homework',
        canActivate: [
          studentGuard,
          rightsGuard(MODULE_CODES.lms, AccessRight.View),
          moduleGuard(MODULE_CODES.lms),
        ],
        loadComponent: () =>
          import('./features/student-homework/student-homework.page').then(
            (m) => m.StudentHomeworkPage,
          ),
      },
      {
        path: 'my-attendance',
        canActivate: [
          studentGuard,
          rightsGuard(MODULE_CODES.attendance, AccessRight.View),
          moduleGuard(MODULE_CODES.attendance),
        ],
        loadComponent: () =>
          import('./features/student-attendance/student-attendance.page').then(
            (m) => m.StudentAttendancePage,
          ),
      },
      {
        path: 'my-results',
        canActivate: [
          studentGuard,
          rightsGuard(MODULE_CODES.exams, AccessRight.View),
          moduleGuard(MODULE_CODES.exams),
        ],
        loadComponent: () =>
          import('./features/student-results/student-results.page').then(
            (m) => m.StudentResultsPage,
          ),
      },
      {
        path: 'my-timetable',
        canActivate: [
          studentGuard,
          rightsGuard(MODULE_CODES.timetable, AccessRight.View),
          moduleGuard(MODULE_CODES.timetable),
        ],
        loadComponent: () =>
          import('./features/student-timetable/student-timetable.page').then(
            (m) => m.StudentTimetablePage,
          ),
      },
      {
        path: 'my-children',
        canActivate: [
          parentGuard,
          moduleGuard(MODULE_CODES.students),
        ],
        loadComponent: () =>
          import('./features/my-children/my-children.page').then(
            (m) => m.MyChildrenPage,
          ),
      },
    ],
  },
  {
    // An address the app does not have shows a clear message instead of a silent redirect (EDP-99).
    path: '**',
    loadComponent: () =>
      import('./features/not-found/not-found.page').then((m) => m.NotFoundPage),
  },
];
