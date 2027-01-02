import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { BarChartComponent, BarChartItem } from '../../../shared/components/bar-chart/bar-chart.component';
import { DonutChartComponent, DonutSlice } from '../../../shared/components/donut-chart/donut-chart.component';
import { SchoolCampusOverviewDto } from '../../../web-api-client';

const MAX_BARS = 8;

/**
 * Real-data charts for the master dashboard powered by ApexCharts (ng-apexcharts): a donut of schools by active
 * status, a donut of schools by subscription status, and a horizontal bar chart of campuses per school.
 */
@Component({
  selector: 'app-overview-charts',
  imports: [MatCardModule, BarChartComponent, DonutChartComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './overview-charts.component.html',
  styleUrl: './overview-charts.component.css',
})
export class OverviewChartsComponent {
  readonly schools = input.required<readonly SchoolCampusOverviewDto[]>();

  protected readonly schoolTotal = computed(() => this.schools().length);

  protected readonly activeSlices = computed<DonutSlice[]>(() => {
    const list = this.schools();
    const active = list.filter((s) => s.isActive).length;
    return [
      { key: 'active', label: $localize`:@@overview.chart.active:Active`, count: active, color: '#00ceb6' },
      { key: 'inactive', label: $localize`:@@overview.chart.inactive:Inactive`, count: list.length - active, color: '#ff6692' },
    ];
  });

  protected readonly activeSummary = computed(() => {
    const [active, inactive] = this.activeSlices();
    return $localize`:@@overview.chart.statusSummary:${active.count}:active: active and ${inactive.count}:inactive: inactive schools`;
  });

  protected readonly subscriptionSlices = computed<DonutSlice[]>(() => {
    const counts = { trial: 0, active: 0, pastDue: 0, suspended: 0, cancelled: 0, none: 0 };
    for (const school of this.schools()) {
      const status = school.subscriptionStatus as unknown as string | undefined;
      if (status === 'Trial') counts.trial++;
      else if (status === 'Active') counts.active++;
      else if (status === 'PastDue') counts.pastDue++;
      else if (status === 'Suspended') counts.suspended++;
      else if (status === 'Cancelled') counts.cancelled++;
      else counts.none++;
    }
    return [
      { key: 'trial', label: $localize`:@@overview.chart.trial:Trial`, count: counts.trial, color: '#539bff' },
      { key: 'active', label: $localize`:@@overview.chart.subActive:Active plan`, count: counts.active, color: '#00ceb6' },
      { key: 'pastDue', label: $localize`:@@overview.chart.pastDue:Past due`, count: counts.pastDue, color: '#ffae1f' },
      { key: 'suspended', label: $localize`:@@overview.chart.suspended:Suspended`, count: counts.suspended, color: '#ff6692' },
      { key: 'cancelled', label: $localize`:@@overview.chart.cancelled:Cancelled`, count: counts.cancelled, color: '#8965e5' },
      { key: 'none', label: $localize`:@@overview.chart.noSubscription:No subscription`, count: counts.none, color: '#94a3b8' },
    ];
  });

  protected readonly subscriptionSummary = computed(() => {
    const [trial, active, pastDue, suspended, cancelled, none] = this.subscriptionSlices();
    return $localize`:@@overview.chart.subscriptionSummary:${trial.count}:trial: on trial, ${active.count}:active: on an active plan, ${pastDue.count}:pastDue: past due, ${suspended.count}:suspended: suspended, ${cancelled.count}:cancelled: cancelled and ${none.count}:none: with no subscription`;
  });

  protected readonly campusBars = computed<BarChartItem[]>(() => {
    const sorted = this.schools()
      .map((s) => ({ name: s.name, value: s.campuses.length }))
      .sort((a, b) => b.value - a.value || a.name.localeCompare(b.name));
    const shown = sorted.slice(0, MAX_BARS);
    const rest = sorted.slice(MAX_BARS).reduce((sum, s) => sum + s.value, 0);
    return rest > 0 ? [...shown, { name: $localize`:@@overview.chart.otherSchools:Other schools`, value: rest }] : shown;
  });

  protected readonly hasCampuses = computed(() => this.campusBars().some((b) => (b.value ?? 0) > 0));
}
