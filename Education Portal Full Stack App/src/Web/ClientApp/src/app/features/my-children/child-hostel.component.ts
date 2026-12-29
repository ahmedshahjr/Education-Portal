import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { MyChildHostelDto, OutPassStatus } from '../../web-api-client';

/** The selected child's hostel bed and out-passes. */
@Component({
  selector: 'app-child-hostel',
  imports: [LocalDatePipe, EmptyStateComponent, LoadingStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './child-hostel.component.html',
  styleUrl: './my-children.page.css',
})
export class ChildHostelComponent {
  /** Null while it loads. */
  readonly records = input.required<MyChildHostelDto | null>();
  readonly error = input.required<string | null>();

  protected outPassLabel(status: OutPassStatus): string {
    switch (status) {
      case OutPassStatus.Authorized:
        return $localize`:@@myChildren.outPassAuthorized:Out on pass`;
      case OutPassStatus.Returned:
        return $localize`:@@myChildren.outPassReturned:Returned`;
      default:
        return $localize`:@@myChildren.outPassRequested:Waiting for the warden`;
    }
  }
}
