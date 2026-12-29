import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { BarChartComponent, BarChartItem } from '../../../shared/components/bar-chart/bar-chart.component';
import { SchoolCampusOverviewDto } from '../../../web-api-client';

/** One slice of a donut: how many schools are in one state. */
export interface RingSlice<K extends string> {
  readonly key: K;
  readonly label: string;
  readonly count: number;
  readonly dash: string;
  readonly offset: number;
}

export type ActiveKey = 'active' | 'inactive';
export type SubscriptionKey = 'trial' | 'active' | 'pastDue' | 'suspended' | 'cancelled' | 'none';

/** Radius and circumference of the donut ring, in SVG units. */
const RADIUS = 40;
const CIRCUMFERENCE = 2 * Math.PI * RADIUS;

/** Most schools shown as bars; the rest are summed into one "other" bar so the chart stays readable. */
const MAX_BARS = 8;

/**
 * Turns counts into donut slices: each slice's dash and offset on the ring, so the arcs add up to the whole ring. A slice
 * with no schools is left out of the drawing by the template, but stays in the legend with its zero count.
 */
function ringSlices<K extends string>(items: readonly { key: K; label: string; count: number }[]): RingSlice<K>[] {
  const total = items.reduce((sum, item) => sum + item.count, 0);
  let consumed = 0;
  return items.map(({ key, label, count }) => {
    const length = total === 0 ? 0 : (count / total) * CIRCUMFERENCE;
    const slice: RingSlice<K> = { key, label, count, dash: `${length} ${CIRCUMFERENCE - length}`, offset: -consumed };
    consumed += length;
    return slice;
  });
}

/**
 * Real-data charts for the master dashboard, drawn with SVG and CSS only (no chart library): a donut of schools by active
 * status, a donut of schools by subscription status and a bar chart of campuses per school. All of them read the list the
 * page already loaded, so the numbers are the server's, never invented. Colours come from the theme tokens, so light, dark
 * and brand changes follow them. Every chart also has a text list of its values, so no information is carried by colour alone.
 */
@Component({
  selector: 'app-overview-charts',
  imports: [MatCardModule, NgTemplateOutlet, BarChartComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './overview-charts.component.html',
  styleUrl: './overview-charts.component.css',
})
export class OverviewChartsComponent {
  readonly schools = input.required<readonly SchoolCampusOverviewDto[]>();

  protected readonly radius = RADIUS;
  protected readonly schoolTotal = computed(() => this.schools().length);

  protected readonly activeSlices = computed(() => {
    const list = this.schools();
    const active = list.filter((s) => s.isActive).length;
    return ringSlices<ActiveKey>([
      { key: 'active', label: $localize`:@@overview.chart.active:Active`, count: active },
      { key: 'inactive', label: $localize`:@@overview.chart.inactive:Inactive`, count: list.length - active },
    ]);
  });

  /** The active donut's accessible summary, in one sentence a screen reader can read out. */
  protected readonly activeSummary = computed(() => {
    const [active, inactive] = this.activeSlices();
    return $localize`:@@overview.chart.statusSummary:${active.count}:active: active and ${inactive.count}:inactive: inactive schools`;
  });

  /**
   * The subscription donut: each school counted once by its subscription status. The server sends the status by name
   * ("Trial", "Active", ...) or nothing for a school with no subscription. The generated type for that field is a class, so
   * the value is read as the string it is at runtime.
   */
  protected readonly subscriptionSlices = computed(() => {
    const counts: Record<SubscriptionKey, number> = { trial: 0, active: 0, pastDue: 0, suspended: 0, cancelled: 0, none: 0 };
    for (const school of this.schools()) {
      const status = school.subscriptionStatus as unknown as string | undefined;
      if (status === 'Trial') counts.trial++;
      else if (status === 'Active') counts.active++;
      else if (status === 'PastDue') counts.pastDue++;
      else if (status === 'Suspended') counts.suspended++;
      else if (status === 'Cancelled') counts.cancelled++;
      else counts.none++;
    }
    return ringSlices<SubscriptionKey>([
      { key: 'trial', label: $localize`:@@overview.chart.trial:Trial`, count: counts.trial },
      { key: 'active', label: $localize`:@@overview.chart.subActive:Active plan`, count: counts.active },
      { key: 'pastDue', label: $localize`:@@overview.chart.pastDue:Past due`, count: counts.pastDue },
      { key: 'suspended', label: $localize`:@@overview.chart.suspended:Suspended`, count: counts.suspended },
      { key: 'cancelled', label: $localize`:@@overview.chart.cancelled:Cancelled`, count: counts.cancelled },
      { key: 'none', label: $localize`:@@overview.chart.noSubscription:No subscription`, count: counts.none },
    ]);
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
