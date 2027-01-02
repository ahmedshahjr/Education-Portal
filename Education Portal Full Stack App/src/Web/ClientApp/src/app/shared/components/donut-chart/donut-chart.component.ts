import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { ApexChart, ApexDataLabels, ApexLegend, ApexPlotOptions, ApexStates, ApexStroke, ApexTheme, ApexTooltip, ChartComponent } from 'ng-apexcharts';
import { LayoutService } from '../../../core/layout/layout.service';

export interface DonutSlice {
  readonly key: string;
  readonly label: string;
  readonly count: number;
  readonly color: string;
}

const HAS_SVG_LAYOUT = typeof SVGGraphicsElement !== 'undefined' && typeof SVGGraphicsElement.prototype.getBBox === 'function';

/** Reusable MaterialM donut chart powered by ApexCharts (ng-apexcharts) with an accessible legend summary. */
@Component({
  selector: 'app-donut-chart',
  imports: [ChartComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './donut-chart.component.html',
  styleUrl: './donut-chart.component.css',
})
export class DonutChartComponent {
  private readonly layout = inject(LayoutService);

  readonly slices = input.required<readonly DonutSlice[]>();
  readonly total = input.required<string | number>();
  readonly summary = input.required<string>();
  readonly height = input<number>(240);

  protected readonly canRenderChart = HAS_SVG_LAYOUT;

  protected readonly series = computed<number[]>(() => this.slices().map((s) => s.count));
  protected readonly labels = computed<string[]>(() => this.slices().map((s) => s.label));
  protected readonly colors = computed<string[]>(() => this.slices().map((s) => s.color));

  protected readonly chart = computed<ApexChart>(() => ({
    type: 'donut',
    height: this.height(),
    fontFamily: "'Manrope', system-ui, -apple-system, sans-serif",
    background: 'transparent',
    toolbar: { show: false },
  }));

  protected readonly plotOptions = computed<ApexPlotOptions>(() => ({
    pie: {
      donut: {
        size: '70%',
        labels: {
          show: true,
          total: {
            show: true,
            showAlways: true,
            label: '',
            formatter: () => String(this.total()),
          },
        },
      },
    },
  }));

  protected readonly dataLabels: ApexDataLabels = { enabled: false };
  protected readonly legend: ApexLegend = { show: false };
  protected readonly stroke: ApexStroke = { width: 2, colors: ['transparent'] };
  protected readonly states: ApexStates = { hover: { filter: { type: 'lighten' } } };
  protected readonly theme = computed<ApexTheme>(() => ({ mode: this.layout.isDark() ? 'dark' : 'light' }));
  protected readonly tooltip = computed<ApexTooltip>(() => ({ theme: this.layout.isDark() ? 'dark' : 'light' }));
}
