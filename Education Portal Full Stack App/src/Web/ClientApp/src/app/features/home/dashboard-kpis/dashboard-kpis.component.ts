import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, effect, inject, output, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTabsModule } from '@angular/material/tabs';
import { provideNativeDateAdapter } from '@angular/material/core';
import { ConnectivityService } from '../../../core/http/connectivity.service';
import { RightsService } from '../../../core/rights/rights.service';
import { BarChartItem } from '../../../shared/components/bar-chart/bar-chart.component';
import { CampusFilterComponent, CampusOption } from '../../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../../shared/components/campus-filter/load-campus-options';
import { DonutSlice } from '../../../shared/components/donut-chart/donut-chart.component';
import { StatCardComponent, StatCardTone } from '../../../shared/components/stat-card/stat-card.component';
import { AppIconName } from '../../../shared/models/navigation.models';
import { AccessRight, AcademicYearDto, AcademicYearsClient, CampusesClient, DashboardKpisDto, KpiCardDto, KpiMoneyCardDto, ModuleCode } from '../../../web-api-client';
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

/** Canonical top-4 headline KPI keys; narrower roles fall back to their own returned count cards. */
export const HEADLINE_KPI_KEYS = [
  'active-students',
  'active-staff',
  'attendance-rate',
  'fee-collection-rate',
] as const;

/** Headline money KPIs promoted when a role (e.g. Accountant) has fewer than 4 count cards. */
export const HEADLINE_MONEY_KEYS = [
  'fees-collected',
  'fees-billed',
  'cash-bank-position',
  'profit-and-loss',
] as const;

export interface DashboardFeesChartData {
  readonly donutSlices: readonly DonutSlice[];
  readonly donutTotal: string;
  readonly donutSummary: string;
  readonly collectionItems: readonly BarChartItem[];
}

export interface KpiCardGroup {
  readonly id: 'students' | 'finance' | 'staff' | 'academics';
  readonly label: string;
  readonly cards: readonly KpiCardDto[];
  readonly moneyCards: readonly KpiMoneyCardDto[];
}

/**
 * School dashboard KPIs (EDP-50 / UI-3.2):
 * - Top: 4 headline KPI stat tiles (whole-card tappable with corner › when user has permission; no separate Open button).
 * - Middle: projected charts + recent admissions slot.
 * - Bottom: Filters + Export CSV/PDF + remaining role cards grouped into pill tabs (Students, Finance, Staff, Academics).
 * Server enforces role/campus/module access; card-set picker never widens access.
 */
@Component({
  selector: 'app-dashboard-kpis',
  imports: [
    CurrencyPipe,
    DecimalPipe,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatTabsModule,
    CampusFilterComponent,
    StatCardComponent,
  ],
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
  private readonly rights = inject(RightsService);
  private readonly destroyRef = inject(DestroyRef);

  readonly feesChartsChange = output<DashboardFeesChartData>();

  protected readonly skeletonPlaceholders = [1, 2, 3, 4] as const;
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

  /** Top 4 headline KPI cards: prioritizes the 4 canonical school KPIs, then fills from remaining count cards for narrower roles. */
  protected readonly headlineCards = computed<readonly KpiCardDto[]>(() => {
    const all = this.cards() ?? [];
    const picked: KpiCardDto[] = [];
    const pickedKeys = new Set<string>();
    for (const key of HEADLINE_KPI_KEYS) {
      const match = all.find((c) => c.key === key);
      if (match) {
        picked.push(match);
        pickedKeys.add(match.key);
      }
    }
    for (const card of all) {
      if (picked.length >= 4) {
        break;
      }
      if (!pickedKeys.has(card.key)) {
        picked.push(card);
        pickedKeys.add(card.key);
      }
    }
    return picked;
  });

  /** Money cards promoted into the top-4 headline row when fewer than 4 count cards exist (e.g. Accountant view). */
  protected readonly headlineMoneyCards = computed<readonly KpiMoneyCardDto[]>(() => {
    const slots = 4 - this.headlineCards().length;
    if (slots <= 0) {
      return [];
    }
    const all = this.moneyCards();
    const picked: KpiMoneyCardDto[] = [];
    const pickedKeys = new Set<string>();
    for (const key of HEADLINE_MONEY_KEYS) {
      if (picked.length >= slots) break;
      const match = all.find((m) => m.key === key);
      if (match) {
        picked.push(match);
        pickedKeys.add(match.key);
      }
    }
    for (const card of all) {
      if (picked.length >= slots) break;
      if (!pickedKeys.has(card.key)) {
        picked.push(card);
        pickedKeys.add(card.key);
      }
    }
    return picked;
  });

  protected readonly remainingCards = computed<readonly KpiCardDto[]>(() => {
    const headlineKeys = new Set(this.headlineCards().map((c) => c.key));
    return (this.cards() ?? []).filter((c) => !headlineKeys.has(c.key));
  });

  protected readonly remainingMoneyCards = computed<readonly KpiMoneyCardDto[]>(() => {
    const headlineKeys = new Set(this.headlineMoneyCards().map((c) => c.key));
    return this.moneyCards().filter((c) => !headlineKeys.has(c.key));
  });

  /** Remaining count + money cards grouped into domain pill tabs so 27 cards are never dumped at once. */
  protected readonly cardGroups = computed<readonly KpiCardGroup[]>(() => {
    const rem = this.remainingCards();
    const money = this.remainingMoneyCards();
    const groups: KpiCardGroup[] = [
      {
        id: 'students',
        label: $localize`:@@students.title:Students`,
        cards: rem.filter((c) => c.module === 'Students' || c.module === 'Admissions' || c.module === 'Attendance'),
        moneyCards: [],
      },
      {
        id: 'finance',
        label: $localize`:@@nav.finance:Finance`,
        cards: rem.filter((c) => c.module === 'Fees' || c.module === 'Accounting'),
        moneyCards: money,
      },
      {
        id: 'staff',
        label: $localize`:@@nav.staff:Staff`,
        cards: rem.filter((c) => c.module === 'Staff' || c.module === 'HrPayroll'),
        moneyCards: [],
      },
      {
        id: 'academics',
        label: $localize`:@@nav.academics:Academics`,
        cards: rem.filter(
          (c) =>
            c.module !== 'Students' &&
            c.module !== 'Admissions' &&
            c.module !== 'Attendance' &&
            c.module !== 'Fees' &&
            c.module !== 'Accounting' &&
            c.module !== 'Staff' &&
            c.module !== 'HrPayroll'
        ),
        moneyCards: [],
      },
    ];
    return groups.filter((g) => g.cards.length > 0 || g.moneyCards.length > 0);
  });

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

    effect(() => {
      const cards = this.cards() ?? [];
      const money = this.moneyCards();
      this.feesChartsChange.emit(this.buildFeesChartData(cards, money));
    });
  }

  protected kpiTone(card: { module?: string }): StatCardTone {
    switch (card.module) {
      case 'Students': return 'primary';
      case 'Staff': return 'secondary';
      case 'Attendance': return 'success';
      case 'Fees':
      case 'Accounting': return 'warning';
      case 'Admissions': return 'info';
      case 'HrPayroll': return 'error';
      default: return 'primary';
    }
  }

  protected kpiIcon(card: { module?: string }): AppIconName {
    switch (card.module) {
      case 'Students': return 'users';
      case 'Staff': return 'user-circle';
      case 'Attendance': return 'calendar';
      case 'Fees':
      case 'Accounting': return 'dollar-sign';
      case 'Admissions': return 'user-plus';
      case 'HrPayroll': return 'file-text';
      default: return 'bar-chart-3';
    }
  }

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

  protected choose(campusId: string | null): void {
    this.selectedCampus.set(campusId);
    this.load();
  }

  protected chooseView(view: DashboardViewName): void {
    this.view.set(view);
    this.load();
  }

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

  private buildFeesChartData(cards: readonly KpiCardDto[], money: readonly KpiMoneyCardDto[]): DashboardFeesChartData {
    const rateCard = cards.find((c) => c.key === 'fee-collection-rate');
    let donutSlices: DonutSlice[] = [];
    let donutTotal = '';
    let donutSummary = '';
    if (rateCard) {
      const paid = Math.max(0, Math.min(100, Math.round(rateCard.value)));
      const remaining = Math.max(0, 100 - paid);
      donutSlices = [
        { key: 'paid', label: $localize`:@@dashboard.kpi.feesCollected:Fees collected`, count: paid, color: '#00ceb6' },
        { key: 'outstanding', label: $localize`:@@dashboard.kpi.feesNotDue:Fees not yet due`, count: remaining, color: '#ffae1f' },
      ];
      donutTotal = `${paid}%`;
      donutSummary = `${paid}% / ${remaining}%`;
    }

    const bucketKeys = ['fees-collected', 'fees-not-due', 'fees-overdue-1-30', 'fees-overdue-31-60', 'fees-overdue'] as const;
    const collectionItems: BarChartItem[] = [];
    for (const key of bucketKeys) {
      const match = money.find((m) => m.key === key);
      if (match && match.totals.length > 0) {
        const primaryTotal = match.totals[0].amount;
        collectionItems.push({ name: this.label(match), value: primaryTotal });
      }
    }
    return { donutSlices, donutTotal, donutSummary, collectionItems };
  }

  protected label(card: { key: string }): string {
    return { ...schoolKpiLabels(), ...feeKpiLabels() }[card.key] ?? '';
  }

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

  protected campusQuery(): { campusId: string | null } {
    return { campusId: this.selectedCampus() };
  }

  /**
   * The screen a card drills into, or null when the card has no route OR the user does not hold View permission
   * for its module (so non-permitted cards render as static tiles with no › arrow).
   */
  protected drillDown(card: { key: string; module?: string }): string | null {
    const route = SCHOOL_KPI_ROUTES[card.key] ?? FEE_KPI_ROUTES[card.key] ?? null;
    if (!route) {
      return null;
    }
    if (this.rights.loaded() && card.module) {
      const campusId = this.selectedCampus() ?? undefined;
      if (!this.rights.can(card.module as ModuleCode, AccessRight.View, campusId)) {
        return null;
      }
    }
    return route;
  }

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

  protected exportCsv(): void {
    const cards = this.cards();
    if (!cards || this.isEmpty()) {
      return;
    }
    const allCampuses = $localize`:@@dashboard.kpi.allCampuses:All campuses`;
    const csv = kpiCardsToCsv(cards, (card) => this.label(card), allCampuses, this.moneyCards());
    this.download('Csv', () => new Blob([csv], { type: 'text/csv;charset=utf-8' }), 'dashboard-kpis.csv');
  }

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
