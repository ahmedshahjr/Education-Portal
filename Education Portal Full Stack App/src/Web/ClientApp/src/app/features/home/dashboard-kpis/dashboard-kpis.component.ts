import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { provideNativeDateAdapter } from '@angular/material/core';
import { RouterLink } from '@angular/router';
import { CampusFilterComponent, CampusOption } from '../../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../../shared/components/campus-filter/load-campus-options';
import { AcademicYearDto, AcademicYearsClient, CampusesClient, DashboardKpisDto, KpiCardDto, KpiMoneyCardDto } from '../../../web-api-client';
import { DashboardKpisApi, DashboardViewName } from './dashboard-kpis.api';
import { kpiCardsToCsv, kpiRows } from './kpi-csv';
import { kpiRowsToPdf } from './kpi-pdf';
import { dateKey, fromApiDate } from '../../academic-calendar/academic-calendar.logic';

/**
 * The live KPI cards of the school dashboard (EDP-50). The server decides which cards the user may see and filters every number
 * by campus and period; this component shows them, filters by campus and period, links each card to its screen and exports what
 * is on screen. A card the server leaves out is not drawn, so a user without a module or right sees fewer cards, not zeros.
 */
@Component({
  selector: 'app-dashboard-kpis',
  imports: [CurrencyPipe, DecimalPipe, MatButtonModule, MatCardModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule, RouterLink, CampusFilterComponent],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './dashboard-kpis.component.html',
  styleUrl: './dashboard-kpis.component.scss',
})
export class DashboardKpisComponent {
  private readonly dashboard = inject(DashboardKpisApi);
  private readonly campusesClient = inject(CampusesClient);
  private readonly yearsClient = inject(AcademicYearsClient);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly cards = signal<KpiCardDto[] | null>(null);
  protected readonly moneyCards = signal<KpiMoneyCardDto[]>([]);
  protected readonly failed = signal(false);
  protected readonly campuses = signal<readonly CampusOption[]>([]);
  protected readonly selectedCampus = signal<string | null>(null);
  protected readonly from = signal<Date | null>(null);
  protected readonly to = signal<Date | null>(null);
  protected readonly years = signal<readonly AcademicYearDto[]>([]);
  protected readonly selectedYear = signal<string | null>(null);
  protected readonly view = signal<DashboardViewName>('All');
  protected readonly viewOptions: readonly DashboardViewName[] = ['All', 'Principal', 'Accountant', 'HrManager', 'AcademicCoordinator', 'Admissions'];

  /** The same rule the server applies: the period's last day is not before its first day. Mirrored so the page says so first. */
  protected readonly periodValid = computed(() => {
    const from = this.from();
    const to = this.to();
    return !from || !to || to.getTime() >= from.getTime();
  });

  protected readonly isEmpty = computed(() => (this.cards()?.length ?? 0) + this.moneyCards().length === 0);

  constructor() {
    this.load();
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.choose(id));
    this.yearsClient
      .getAcademicYears(undefined)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (years) => this.years.set(years), error: () => this.years.set([]) });
  }

  /** Sets the period to an academic year's first and last day, or clears the period for `null`. */
  protected chooseYear(yearId: string | null): void {
    const year = this.years().find((y) => y.id === yearId);
    if (!year) {
      this.choosePeriod(null, null);
      this.selectedYear.set(null);
      return;
    }
    this.choosePeriod(fromApiDate(year.startDate), fromApiDate(year.endDate));
    this.selectedYear.set(yearId);
  }

  /** Filters every card to one campus, or to all campuses for `null`. */
  protected choose(campusId: string | null): void {
    this.selectedCampus.set(campusId);
    this.load();
  }

  /** Shows one card set: all of them, the principal's or the accountant's. */
  protected chooseView(view: DashboardViewName): void {
    this.view.set(view);
    this.load();
  }

  /** Sets the first and last day of the period and reloads the cards. An incomplete or reversed period is not sent. */
  protected choosePeriod(from: Date | null, to: Date | null): void {
    this.selectedYear.set(null);
    this.from.set(from);
    this.to.set(to);
    if (this.periodValid()) {
      this.load();
    }
  }

  private load(): void {
    if (!this.periodValid()) {
      return;
    }
    this.failed.set(false);
    this.dashboard
      .kpis(this.selectedCampus(), this.from(), this.to(), this.view())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (dto: DashboardKpisDto) => {
          this.cards.set(dto.cards);
          this.moneyCards.set(dto.moneyCards);
        },
        error: () => this.failed.set(true),
      });
  }

  /** The label of a KPI card, by its key. Unknown keys are not shown. */
  protected label(card: { key: string }): string {
    switch (card.key) {
      case 'active-students':
        return $localize`:@@dashboard.kpi.activeStudents:Active students`;
      case 'active-staff':
        return $localize`:@@dashboard.kpi.activeStaff:Active staff`;
      case 'fees-collected':
        return $localize`:@@dashboard.kpi.feesCollected:Fees collected`;
      case 'fees-overdue':
        return $localize`:@@dashboard.kpi.defaulters61Plus:Fees over 60 days overdue`;
      case 'fees-billed':
        return $localize`:@@dashboard.kpi.feesBilled:Fees billed`;
      case 'cash-bank-position':
        return $localize`:@@dashboard.kpi.cashBankPosition:Cash and bank position`;
      case 'profit-and-loss':
        return $localize`:@@dashboard.kpi.profitAndLoss:Profit for the period`;
      case 'open-enquiries':
        return $localize`:@@dashboard.kpi.openEnquiries:Open enquiries`;
      case 'teaching-staff':
        return $localize`:@@dashboard.kpi.teachingStaff:Teaching staff`;
      case 'non-teaching-staff':
        return $localize`:@@dashboard.kpi.nonTeachingStaff:Non-teaching staff`;
      case 'pending-leaves':
        return $localize`:@@dashboard.kpi.pendingLeaves:Leave requests waiting`;
      case 'pending-mark-sheets':
        return $localize`:@@dashboard.kpi.pendingMarkSheets:Mark sheets to approve`;
      case 'pending-concessions':
        return $localize`:@@dashboard.kpi.pendingConcessions:Fee concessions to decide`;
      case 'active-enrolments':
        return $localize`:@@dashboard.kpi.activeEnrolments:Active enrolments`;
      case 'todays-absences':
        return $localize`:@@dashboard.kpi.todaysAbsences:Absences today`;
      case 'attendance-rate':
        return $localize`:@@dashboard.kpi.attendanceRate:Attendance today (%)`;
      case 'staff-attendance-rate':
        return $localize`:@@dashboard.kpi.staffAttendanceRate:Staff attendance today (%)`;
      case 'expiring-clearances':
        return $localize`:@@dashboard.kpi.expiringClearances:Expiring clearances and licences`;
      case 'fee-collection-rate':
        return $localize`:@@dashboard.kpi.collectionRate:Fees collected of billed (%)`;
      case 'fees-not-due':
        return $localize`:@@dashboard.kpi.feesNotDue:Fees not yet due`;
      case 'fees-overdue-1-30':
        return $localize`:@@dashboard.kpi.overdue1To30:Fees 1 to 30 days overdue`;
      case 'fees-overdue-31-60':
        return $localize`:@@dashboard.kpi.overdue31To60:Fees 31 to 60 days overdue`;
      case 'todays-counter-collection':
        return $localize`:@@dashboard.kpi.todayCounter:Counter collection today`;
      case 'todays-online-collection':
        return $localize`:@@dashboard.kpi.todayOnline:Online collection today`;
      case 'month-fees-collected':
        return $localize`:@@dashboard.kpi.monthCollected:Collected this month`;
      case 'month-fees-billed':
        return $localize`:@@dashboard.kpi.monthBilled:Billed this month (target)`;
      case 'unreconciled-payouts':
        return $localize`:@@dashboard.kpi.unreconciledPayouts:Unreconciled gateway payouts`;
      default:
        return '';
    }
  }

  /** The name of a card set, shown in the view picker. */
  protected viewLabel(view: DashboardViewName): string {
    switch (view) {
      case 'Principal':
        return $localize`:@@dashboard.kpi.viewPrincipal:Principal`;
      case 'Accountant':
        return $localize`:@@dashboard.kpi.viewAccountant:Accountant`;
      case 'HrManager':
        return $localize`:@@dashboard.kpi.viewHrManager:HR manager`;
      case 'AcademicCoordinator':
        return $localize`:@@dashboard.kpi.viewAcademic:Academic coordinator`;
      case 'Admissions':
        return $localize`:@@dashboard.kpi.viewAdmissions:Admissions`;
      default:
        return $localize`:@@dashboard.kpi.viewAll:All cards`;
    }
  }

  /** The campus the drill-down opens with: the campus chosen on the dashboard, or none for every campus. */
  protected campusQuery(): { campusId: string | null } {
    return { campusId: this.selectedCampus() };
  }

  /** The screen a card drills into, or null when the card has none. */
  protected drillDown(card: { key: string }): string | null {
    switch (card.key) {
      case 'active-students':
        return '/students';
      case 'active-staff':
      case 'teaching-staff':
      case 'non-teaching-staff':
        return '/staff';
      case 'fees-collected':
        return '/fees/receipts';
      case 'fees-overdue':
        return '/fees/aging';
      case 'fees-billed':
        return '/fees/invoices';
      case 'cash-bank-position':
        return '/bank-reconciliation';
      case 'profit-and-loss':
        return '/financial-reports';
      case 'pending-leaves':
        return '/staff-leave';
      case 'pending-mark-sheets':
        return '/exam-terms';
      case 'pending-concessions':
        return '/fees/concessions';
      case 'active-enrolments':
        return '/class-offerings';
      case 'todays-absences':
      case 'attendance-rate':
        return '/attendance';
      case 'staff-attendance-rate':
        return '/staff-attendance';
      case 'open-enquiries':
        return '/admissions';
      case 'expiring-clearances':
        return '/staff-clearances';
      case 'fee-collection-rate':
        return '/fees/invoices';
      case 'fees-not-due':
        return '/fees/aging';
      case 'fees-overdue-1-30':
        return '/fees/aging';
      case 'fees-overdue-31-60':
        return '/fees/aging';
      case 'todays-counter-collection':
        return '/fees/receipts';
      case 'todays-online-collection':
        return '/fees/receipts';
      case 'month-fees-collected':
        return '/fees/receipts';
      case 'month-fees-billed':
        return '/fees/invoices';
      case 'unreconciled-payouts':
        return '/bank-reconciliation';
      default:
        return null;
    }
  }

  /** Exports the cards on screen as CSV, so the file shows the same numbers as the page. */
  /** The dashboard table as a PDF: the title, the campus and period on screen, then every row (EDP-50). */
  protected exportPdf(): void {
    const cards = this.cards();
    if (!cards || this.isEmpty()) {
      return;
    }
    const allCampuses = $localize`:@@dashboard.kpi.allCampuses:All campuses`;
    const rows = kpiRows(cards, (card) => this.label(card), allCampuses, this.moneyCards());
    const campus = this.campuses().find((option) => option.id === this.selectedCampus())?.name ?? allCampuses;
    const from = this.from();
    const to = this.to();
    const period = from && to ? `${dateKey(from)} to ${dateKey(to)}` : $localize`:@@dashboard.kpi.allDates:All dates`;
    const title = $localize`:@@dashboard.kpi.pdfTitle:School dashboard`;
    const subtitle = `${campus} · ${period}`;
    const url = URL.createObjectURL(kpiRowsToPdf(rows, title, subtitle));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'dashboard-kpis.pdf';
    link.click();
    URL.revokeObjectURL(url);
  }

  protected exportCsv(): void {
    const cards = this.cards();
    if (!cards || this.isEmpty()) {
      return;
    }
    const allCampuses = $localize`:@@dashboard.kpi.allCampuses:All campuses`;
    const csv = kpiCardsToCsv(cards, (card) => this.label(card), allCampuses, this.moneyCards());
    const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'dashboard-kpis.csv';
    link.click();
    URL.revokeObjectURL(url);
  }
}
