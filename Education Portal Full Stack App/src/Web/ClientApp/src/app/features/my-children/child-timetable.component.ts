import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { TimetableSlotDto } from '../../web-api-client';

/** The selected child's lessons of today. */
@Component({
  selector: 'app-child-timetable',
  imports: [EmptyStateComponent, LoadingStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './child-timetable.component.html',
  styleUrl: './my-children.page.css',
})
export class ChildTimetableComponent {
  /** Null while it loads. */
  readonly records = input.required<readonly TimetableSlotDto[] | null>();
  readonly error = input.required<string | null>();

  /** Clock time without seconds, from the API's "HH:mm:ss". */
  protected clock(value: string): string {
    return value.slice(0, 5);
  }
}
