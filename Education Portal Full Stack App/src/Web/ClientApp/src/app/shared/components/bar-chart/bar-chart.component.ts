import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import {
  ApexAxisChartSeries,
  ApexChart,
  ApexDataLabels,
  ApexFill,
  ApexGrid,
  ApexPlotOptions,
  ApexStroke,
  ApexTheme,
  ApexTooltip,
  ApexXAxis,
  ApexYAxis,
  ChartComponent,
} from 'ng-apexcharts';
import { LayoutService } from '../../../core/layout/layout.service';

/** One bar/point: what it stands for and its value. A null value means "not known", which is not the same as zero. */
export interface BarChartItem {
  readonly name: string;
  readonly value: number | null;
}

export type ApexSeriesVariant = 'column' | 'bar' | 'area';

const HAS_SVG_LAYOUT = typeof SVGGraphicsElement !== 'undefined' && typeof SVGGraphicsElement.prototype.getBBox === 'function';

/**
 * MaterialM chart component powered by ApexCharts (ng-apexcharts). Supports rounded vertical columns,
 * horizontal bars, and smooth gradient area charts, with an accessible text summary for screen readers.
 */
@Component({
  selector: 'app-bar-chart',
  imports: [ChartComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './bar-chart.component.html',
  styleUrl: './bar-chart.component.css',
})
export class BarChartComponent {
  private readonly layout = inject(LayoutService);

  readonly items = input.required<readonly BarChartItem[]>();
  readonly variant = input<ApexSeriesVariant>('column');
  readonly seriesName = input<string>('Value');
  readonly color = input<string>('#00a1ff');
  readonly unit = input<string>('');
  readonly height = input<number>(260);

  protected readonly canRenderChart = HAS_SVG_LAYOUT;

  protected readonly series = computed<ApexAxisChartSeries>(() => [
    {
      name: this.seriesName(),
      data: this.items().map((item) => item.value ?? 0),
    },
  ]);

  protected readonly colors = computed<string[]>(() => [this.color()]);

  protected readonly chart = computed<ApexChart>(() => ({
    type: this.variant() === 'area' ? 'area' : 'bar',
    height: this.height(),
    fontFamily: "'Manrope', system-ui, -apple-system, sans-serif",
    background: 'transparent',
    toolbar: { show: false },
    zoom: { enabled: false },
  }));

  protected readonly plotOptions = computed<ApexPlotOptions>(() => ({
    bar: {
      horizontal: this.variant() === 'bar',
      borderRadius: 6,
      columnWidth: '46%',
      barHeight: '58%',
    },
  }));

  protected readonly stroke = computed<ApexStroke>(() =>
    this.variant() === 'area'
      ? { curve: 'smooth', width: 2.5 }
      : { show: false, width: 0 }
  );

  protected readonly fill = computed<ApexFill>(() =>
    this.variant() === 'area'
      ? {
          type: 'gradient',
          gradient: {
            shadeIntensity: 1,
            opacityFrom: 0.32,
            opacityTo: 0.04,
            stops: [0, 95, 100],
          },
        }
      : { opacity: 1 }
  );

  protected readonly xaxis = computed<ApexXAxis>(() => ({
    categories: this.items().map((item) => item.name),
    axisBorder: { show: false },
    axisTicks: { show: false },
    labels: {
      style: {
        colors: this.layout.isDark() ? 'rgba(255,255,255,0.72)' : '#5a6a78',
        fontSize: '12px',
      },
    },
  }));

  protected readonly yaxis = computed<ApexYAxis>(() => {
    const suffix = this.unit();
    return {
      labels: {
        style: {
          colors: this.layout.isDark() ? 'rgba(255,255,255,0.72)' : '#5a6a78',
          fontSize: '12px',
        },
        formatter: (val: number) => `${Math.round(val)}${suffix}`,
      },
    };
  });

  protected readonly grid = computed<ApexGrid>(() => ({
    borderColor: this.layout.isDark() ? '#2e3f50' : '#e4ebf0',
    strokeDashArray: 4,
  }));

  protected readonly dataLabels: ApexDataLabels = { enabled: false };
  protected readonly theme = computed<ApexTheme>(() => ({ mode: this.layout.isDark() ? 'dark' : 'light' }));
  protected readonly tooltip = computed<ApexTooltip>(() => {
    const suffix = this.unit();
    return {
      theme: this.layout.isDark() ? 'dark' : 'light',
      y: { formatter: (val: number) => `${val}${suffix}` },
    };
  });
}
