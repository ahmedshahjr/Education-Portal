import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export type BadgeTone = 'primary' | 'success' | 'warning' | 'error';

/** A small soft-coloured label, taken from the theme's status badge (Theme Angular, ENG-UI-17). */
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
