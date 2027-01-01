import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, effect, inject, LOCALE_ID, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { forkJoin } from 'rxjs';
import { ConnectivityService } from '../../../core/http/connectivity.service';
import { BarChartComponent, BarChartItem } from '../../../shared/components/bar-chart/bar-chart.component';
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
}

/**
 * The school dashboard's charts (EDP-85): students, staff and enrolments per campus, and the monthly enrolment and attendance
 * trends. Every number comes from the server. A chart the user may not see is left out rather than drawn as zeros.
 */
@Component({
  selector: 'app-school-overview',
  imports: [MatButtonModule, MatCardModule, BarChartComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './school-overview.component.html',
  styleUrl: './school-overview.component.css',
})
export class SchoolOverviewComponent {
  private readonly overview = inject(OverviewClient);
  private readonly connectivity = inject(ConnectivityService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly monthFormat = new Intl.DateTimeFormat(inject(LOCALE_ID), { month: 'short', year: 'numeric', timeZone: 'UTC' });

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
      this.perCampus($localize`:@@overview.school.students:Students per campus`, summary.campuses, (c) => c.students),
      this.perCampus($localize`:@@overview.school.staff:Staff per campus`, summary.campuses, (c) => c.staff),
      this.perCampus($localize`:@@overview.school.enrolments:Active enrolments per campus`, summary.campuses, (c) => c.enrolments),
      this.perMonth($localize`:@@overview.school.newEnrolments:New enrolments per month`, trends.enrolments),
      this.perMonth($localize`:@@overview.school.attendance:Attendance rate per month (%)`, trends.attendance),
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

  private perCampus(title: string, campuses: CampusSummaryDto[], count: (c: CampusSummaryDto) => number | undefined): ChartCard {
    const items = campuses
      .map((c) => ({ name: c.campusName, value: count(c) ?? null }))
      .filter((item) => item.value !== null);
    return { title, items };
  }

  private perMonth(title: string, points: TrendPointDto[] | undefined): ChartCard {
    const items = (points ?? []).map((p) => ({ name: this.monthFormat.format(p.month), value: p.value ?? null }));
    return { title, items };
  }
}
