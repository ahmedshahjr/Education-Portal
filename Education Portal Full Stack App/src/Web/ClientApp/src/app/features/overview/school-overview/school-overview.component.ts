import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, effect, inject, input, LOCALE_ID, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { forkJoin } from 'rxjs';
import { ConnectivityService } from '../../../core/http/connectivity.service';
import { ApexSeriesVariant, BarChartComponent, BarChartItem } from '../../../shared/components/bar-chart/bar-chart.component';
import { DonutChartComponent, DonutSlice } from '../../../shared/components/donut-chart/donut-chart.component';
import { CampusSummaryDto, OverviewClient, SchoolOverviewDto, SchoolTrendsDto, TrendPointDto } from '../../../web-api-client';

function isForbiddenError(error: unknown): boolean {
  if (error instanceof HttpErrorResponse) {
    return error.status === 403;
  }
  return typeof error === 'object' && error !== null && 'status' in error && (error as { status: unknown }).status === 403;
}

/** One chart card: its heading and its bars. */
export interface ChartCard {
  readonly title: string;
  readonly items: readonly BarChartItem[];
  readonly variant: ApexSeriesVariant;
  readonly color: string;
  readonly unit?: string;
}

/**
 * The school dashboard's charts (EDP-85): students, staff and enrolments per campus, and the monthly enrolment and attendance
 * trends. Every number comes from the server. A chart the user may not see is left out rather than drawn as zeros.
 */
@Component({
  selector: 'app-school-overview',
  imports: [MatButtonModule, MatCardModule, BarChartComponent, DonutChartComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './school-overview.component.html',
  styleUrl: './school-overview.component.css',
})
export class SchoolOverviewComponent {
  private readonly overview = inject(OverviewClient);
  private readonly connectivity = inject(ConnectivityService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly monthFormat = new Intl.DateTimeFormat(inject(LOCALE_ID), { month: 'short', year: 'numeric', timeZone: 'UTC' });

  readonly feesDonutSlices = input<readonly DonutSlice[]>([]);
  readonly feesDonutTotal = input<string>('');
  readonly feesDonutSummary = input<string>('');
  readonly feeCollectionItems = input<readonly BarChartItem[]>([]);

  protected readonly skeletonPlaceholders = [1, 2] as const;
  private readonly data = signal<{ summary: SchoolOverviewDto; trends: SchoolTrendsDto } | null>(null);
  protected readonly failed = signal(false);
  protected readonly loading = computed(() => this.data() === null && !this.failed());

  protected readonly charts = computed<ChartCard[]>(() => {
    const data = this.data();
    if (!data) {
      return [];
    }
    const { summary, trends } = data;
    return [
      this.perCampus($localize`:@@overview.school.students:Students per campus`, summary.campuses, (c) => c.students, 'column', '#00a1ff'),
      this.perCampus($localize`:@@overview.school.staff:Staff per campus`, summary.campuses, (c) => c.staff, 'column', '#8965e5'),
      this.perCampus($localize`:@@overview.school.enrolments:Active enrolments per campus`, summary.campuses, (c) => c.enrolments, 'column', '#539bff'),
      this.perMonth($localize`:@@overview.school.newEnrolments:New enrolments per month`, trends.enrolments, 'area', '#00ceb6'),
      this.perMonth($localize`:@@overview.school.attendance:Attendance rate per month (%)`, trends.attendance, 'column', '#00a1ff', '%'),
    ].filter((chart) => chart.items.length > 0);
  });

  constructor() {
    this.load();
    effect(() => {
      const tick = this.connectivity.retryTick();
      if (tick > 0 && untracked(() => this.failed())) {
        untracked(() => this.load());
      }
    });
  }

  protected load(): void {
    this.failed.set(false);
    forkJoin({
      summary: this.overview.getSchoolOverview(undefined),
      trends: this.overview.getSchoolTrends(undefined),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (data) => this.data.set(data),
        error: (error: unknown) => {
          if (isForbiddenError(error)) {
            this.data.set({
              summary: { campuses: [] } as SchoolOverviewDto,
              trends: { enrolments: [], attendance: [] } as SchoolTrendsDto,
            });
            this.failed.set(false);
            return;
          }
          this.failed.set(true);
        },
      });
  }

  private perCampus(title: string, campuses: CampusSummaryDto[], count: (c: CampusSummaryDto) => number | undefined, variant: ApexSeriesVariant = 'column', color = '#00a1ff'): ChartCard {
    const items = campuses
      .map((c) => ({ name: c.campusName, value: count(c) ?? null }))
      .filter((item) => item.value !== null);
    return { title, items, variant, color };
  }

  private perMonth(title: string, points: TrendPointDto[] | undefined, variant: ApexSeriesVariant = 'column', color = '#00a1ff', unit = ''): ChartCard {
    const items = (points ?? []).map((p) => ({ name: this.monthFormat.format(p.month), value: p.value ?? null }));
    return { title, items, variant, color, unit };
  }
}
