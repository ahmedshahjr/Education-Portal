import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { MySectionAttendanceDto } from '../../web-api-client';

/** The selected child's attendance per section (EDP-65). */
@Component({
  selector: 'app-child-attendance',
  imports: [EmptyStateComponent, LoadingStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './child-attendance.component.html',
  styleUrl: './my-children.page.css',
})
export class ChildAttendanceComponent {
  /** Null while it loads. */
  readonly records = input.required<readonly MySectionAttendanceDto[] | null>();
  readonly error = input.required<string | null>();

  protected percentage(value: number | undefined): string {
    return value === undefined || value === null ? '-' : `${Math.round(value)}%`;
  }
}
