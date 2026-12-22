import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { SchoolCampusOverviewDto } from '../../../web-api-client';

/** One slice of the status donut: how many schools are in one state. */
export interface StatusSlice {
  readonly key: 'active' | 'inactive';
  readonly label: string;
  readonly count: number;
  readonly share: number;
  readonly dash: string;
  readonly offset: number;
}

/** One bar of the campuses chart: a school and how many campuses it has. */
export interface CampusBar {
  readonly name: string;
  readonly count: number;
  readonly width: number;
}

/** Radius and circumference of the donut ring, in SVG units. */
const RADIUS = 40;
const CIRCUMFERENCE = 2 * Math.PI * RADIUS;

/** Most schools shown as bars; the rest are summed into one "other" bar so the chart stays readable. */
const MAX_BARS = 8;

/**
 * Two real-data charts for the master dashboard, drawn with SVG and CSS only (no chart library): a donut of schools by
 * active status and a bar chart of campuses per school. Both read the same list the page already loaded, so the numbers
 * are the server's, never invented. Colours come from the theme tokens, so light, dark and brand changes follow them.
 * Every chart also has a text list of its values, so no information is carried by colour alone.
 */
@Component({
  selector: 'app-overview-charts',
  imports: [MatCardModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './overview-charts.component.html',
  styleUrl: './overview-charts.component.css',
})
export class OverviewChartsComponent {
  readonly schools = input.required<readonly SchoolCampusOverviewDto[]>();

  protected readonly radius = RADIUS;

  protected readonly statusSlices = computed<StatusSlice[]>(() => {
    const list = this.schools();
    const active = list.filter((s) => s.isActive).length;
    const inactive = list.length - active;
    const total = list.length;
    let consumed = 0;

    return [
      { key: 'active' as const, label: $localize`:@@overview.chart.active:Active`, count: active },
      { key: 'inactive' as const, label: $localize`:@@overview.chart.inactive:Inactive`, count: inactive },
    ].map(({ key, label, count }) => {
      const share = total === 0 ? 0 : count / total;
      const length = share * CIRCUMFERENCE;
      const slice: StatusSlice = {
        key,
        label,
        count,
        share,
        dash: `${length} ${CIRCUMFERENCE - length}`,
        offset: -consumed,
      };
      consumed += length;
      return slice;
    });
  });

  protected readonly schoolTotal = computed(() => this.schools().length);

  /** The donut's accessible summary, in one sentence a screen reader can read out. */
  protected readonly statusSummary = computed(() => {
    const [active, inactive] = this.statusSlices();
    return $localize`:@@overview.chart.statusSummary:${active.count}:active: active and ${inactive.count}:inactive: inactive schools`;
  });

  protected readonly campusBars = computed<CampusBar[]>(() => {
    const sorted = this.schools()
      .map((s) => ({ name: s.name, count: s.campuses.length }))
      .sort((a, b) => b.count - a.count || a.name.localeCompare(b.name));
    const shown = sorted.slice(0, MAX_BARS);
    const rest = sorted.slice(MAX_BARS).reduce((sum, s) => sum + s.count, 0);
    const bars = rest > 0 ? [...shown, { name: $localize`:@@overview.chart.otherSchools:Other schools`, count: rest }] : shown;
    const max = Math.max(1, ...bars.map((b) => b.count));
    return bars.map((b) => ({ ...b, width: (b.count / max) * 100 }));
  });

  protected readonly hasCampuses = computed(() => this.campusBars().some((b) => b.count > 0));
}
