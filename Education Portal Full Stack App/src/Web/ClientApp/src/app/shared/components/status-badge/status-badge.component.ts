import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export type BadgeTone = 'primary' | 'secondary' | 'success' | 'warning' | 'error' | 'info' | 'neutral';

/** A small soft-coloured status pill with WCAG AA semantic text contrast (>= 4.5:1) in light and dark modes (UI-2.5). */
@Component({
  selector: 'app-status-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './status-badge.component.html',
  styleUrl: './status-badge.component.css',
})
export class StatusBadgeComponent {
  readonly tone = input<BadgeTone>('primary');

  protected readonly toneClass = computed(() => `mm-badge--soft-${this.tone()}`);
}
