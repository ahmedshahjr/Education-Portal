import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** One bar: what it stands for and its value. A null value means "not known", which is not the same as zero. */
export interface BarChartItem {
  readonly name: string;
  readonly value: number | null;
}

/**
 * A horizontal bar chart drawn with CSS from theme tokens. Every bar shows its name and value as text, so nothing is carried
 * by colour or length alone, and logical properties mirror it in right-to-left languages.
 */
@Component({
  selector: 'app-bar-chart',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './bar-chart.component.html',
  styleUrl: './bar-chart.component.css',
})
export class BarChartComponent {
  readonly items = input.required<readonly BarChartItem[]>();

  protected readonly bars = computed(() => {
    const items = this.items();
    const max = Math.max(1, ...items.map((item) => item.value ?? 0));
    return items.map((item) => ({ ...item, width: ((item.value ?? 0) / max) * 100 }));
  });
}
