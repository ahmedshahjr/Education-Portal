import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { MyNoticeDto } from '../../web-api-client';

/** The school notices sent to the signed-in parent (EDP-65). */
@Component({
  selector: 'app-parent-notices',
  imports: [LocalDatePipe, EmptyStateComponent, LoadingStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './parent-notices.component.html',
  styleUrl: './my-children.page.css',
})
export class ParentNoticesComponent {
  /** Null while it loads. */
  readonly records = input.required<readonly MyNoticeDto[] | null>();
  readonly error = input.required<string | null>();
}
