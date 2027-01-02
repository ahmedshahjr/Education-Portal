import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { provideNativeDateAdapter } from '@angular/material/core';
import { RouterLink } from '@angular/router';
import { ConnectivityService } from '../../../core/http/connectivity.service';
import { CampusFilterComponent, CampusOption } from '../../../shared/components/campus-filter/campus-filter.component';
import { StatCardComponent, StatCardTone } from '../../../shared/components/stat-card/stat-card.component';
import { AppIconName } from '../../../shared/models/navigation.models';
import { loadCampusOptions } from '../../../shared/components/campus-filter/load-campus-options';
import { AcademicYearDto, AcademicYearsClient, CampusesClient, DashboardKpisDto, KpiCardDto, KpiMoneyCardDto } from '../../../web-api-client';
import { DashboardKpisApi, DashboardViewName } from './dashboard-kpis.api';
import { FEE_KPI_ROUTES, feeKpiLabels } from './fee-kpi-cards';
import { SCHOOL_KPI_ROUTES, schoolKpiLabels } from './school-kpi-cards';
import { kpiCardsToCsv, kpiRows } from './kpi-csv';
import { kpiRowsToPdf } from './kpi-pdf';
import { dateKey, fromApiDate } from '../../academic-calendar/academic-calendar.logic';

function isForbiddenError(error: unknown): boolean {
  if (error instanceof HttpErrorResponse) {
    return error.status === 403;
  }
  return typeof error === 'object' && error !== null && 'status' in error && (error as { status: unknown }).status === 403;
}

/**
 * The live KPI cards of the school dashboard (EDP-50). The server decides which cards the user may see and filters every number
 * by campus and period; this component shows them, filters by campus and period, links each card to its screen and exports what
 * is on screen. A card the server leaves out is not drawn, so a user without a module or right sees fewer cards, not zeros.
 */
@Component({
  selector: 'app-dashboard-kpis',
  imports: [CurrencyPipe, DecimalPipe, MatButtonModule, MatCardModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule, RouterLink, CampusFilterComponent, StatCardComponent],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './dashboard-kpis.component.html',
  styleUrl: './dashboard-kpis.component.scss',
})
export class DashboardKpisComponent {
  private readonly dashboard = inject(DashboardKpisApi);
  private readonly campusesClient = inject(CampusesClient);
  private readonly yearsClient = inject(AcademicYearsClient);
  private readonly connectivity = inject(ConnectivityService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly skeletonPlaceholders = [1, 2, 3, 4] as const;

  protected kpiTone(card: KpiCardDto): StatCardTone {
    switch (card.module) {
      case 'Students': return 'primary';
      case 'Staff': return 'secondary';
      case 'Attendance': return 'success';
      case 'Fees': return 'warning';
      case 'Admissions': return 'info';
      case 'HrPayroll': return 'error';
      default: return 'primary';
    }
  }

  protected kpiIcon(card: KpiCardDto): AppIconName {
    switch (card.module) {
      case 'Students': return 'users';
      case 'Staff': return 'user-circle';
      case 'Attendance': return 'calendar';
      case 'Fees': return 'dollar-sign';
      case 'Admissions': return 'user-plus';
      case 'HrPayroll': return 'file-text';
      default: return 'bar-chart-3';
    }
  }
  protected readonly cards = signal<KpiCardDto[] | null>(null);
  protected readonly moneyCards = signal<KpiMoneyCardDto[]>([]);
  protected readonly failed = signal(false);
  protected readonly exportFailed = signal(false);
  protected readonly campuses = signal<readonly CampusOption[]>([]);
  protected readonly selectedCampus = signal<string | null>(null);
  protected readonly from = signal<Date | null>(null);
  protected readonly to = signal<Date | null>(null);
  protected readonly years = signal<readonly AcademicYearDto[]>([]);
  protected readonly selectedYear = signal<string | null>(null);
  protected readonly view = signal<DashboardViewName>('All');
  protected readonly viewOptions: readonly DashboardViewName[] = ['All', 'Principal', 'Accountant', 'HrManager', 'AcademicCoordinator', 'Admissions'];

  /** Top 4 headline KPI cards highlighted above the remaining role-set pool cards. */
  protected readonly headlineCards = computed(() => (this.cards() ?? []).slice(0, 4));
  protected readonly remainingCards = computed(() => (this.cards() ?? []).slice(4));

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

    effect(() => {
      const tick = this.connectivity.retryTick();
      if (tick > 0 && untracked(() => this.failed())) {
        untracked(() => this.load());
      }
    });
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

  protected retry(): void {
    this.load();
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
        error: (error: unknown) => {
          if (isForbiddenError(error)) {
            this.cards.set([]);
            this.moneyCards.set([]);
            this.failed.set(false);
            return;
          }
          this.failed.set(true);
        },
      });
  }

  /** The label of a KPI card, by its key. Unknown keys are not shown. */
  protected label(card: { key: string }): string {
    return { ...schoolKpiLabels(), ...feeKpiLabels() }[card.key] ?? '';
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
    return SCHOOL_KPI_ROUTES[card.key] ?? FEE_KPI_ROUTES[card.key] ?? null;
  }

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
    this.download('Pdf', () => kpiRowsToPdf(rows, title, subtitle), 'dashboard-kpis.pdf');
  }

  /** Exports the cards on screen as CSV, so the file shows the same numbers as the page. */
  protected exportCsv(): void {
    const cards = this.cards();
    if (!cards || this.isEmpty()) {
      return;
    }
    const allCampuses = $localize`:@@dashboard.kpi.allCampuses:All campuses`;
    const csv = kpiCardsToCsv(cards, (card) => this.label(card), allCampuses, this.moneyCards());
    this.download('Csv', () => new Blob([csv], { type: 'text/csv;charset=utf-8' }), 'dashboard-kpis.csv');
  }

  /** Records the export first; a file is written only once the server has logged it. */
  private download(format: 'Csv' | 'Pdf', build: () => Blob, fileName: string): void {
    this.exportFailed.set(false);
    this.dashboard
      .recordExport(format, this.selectedCampus(), this.from(), this.to(), this.view())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          const url = URL.createObjectURL(build());
          const link = document.createElement('a');
          link.href = url;
          link.download = fileName;
          link.click();
          URL.revokeObjectURL(url);
        },
        error: () => this.exportFailed.set(true),
      });
  }
}
