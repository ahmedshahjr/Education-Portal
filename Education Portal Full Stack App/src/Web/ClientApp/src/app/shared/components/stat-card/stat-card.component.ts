import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Params, RouterLink } from '@angular/router';
import { AppIconName } from '../../models/navigation.models';
import { AppIconComponent } from '../app-icon/app-icon.component';

export type StatCardTone = 'primary' | 'secondary' | 'success' | 'warning' | 'error' | 'info';

/** Reusable pastel KPI stat tile aligned with MaterialM theme tokens (UI-2.5). Whole card is tappable with a subtle corner › when route is provided. */
@Component({
  selector: 'app-stat-card',
  imports: [NgTemplateOutlet, RouterLink, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './stat-card.component.html',
  styleUrl: './stat-card.component.scss',
})
export class StatCardComponent {
  readonly label = input.required<string>();
  readonly value = input<string | number>('—');
  readonly icon = input<AppIconName>('bar-chart-3');
  readonly tone = input<StatCardTone>('primary');
  readonly subtitle = input<string>('');
  readonly route = input<string | readonly string[] | null>(null);
  readonly queryParams = input<Params | null>(null);
  readonly loading = input<boolean>(false);

  protected readonly toneClass = computed(() => `mm-stat-card--${this.tone()}`);
}
