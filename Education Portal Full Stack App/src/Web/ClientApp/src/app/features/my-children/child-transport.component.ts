import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { MyChildTransportDto } from '../../web-api-client';

/** The selected child's route, stop and pickup time. */
@Component({
  selector: 'app-child-transport',
  imports: [EmptyStateComponent, LoadingStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './child-transport.component.html',
  styleUrl: './my-children.page.css',
})
export class ChildTransportComponent {
  /** Null while it loads. */
  readonly records = input.required<readonly MyChildTransportDto[] | null>();
  readonly error = input.required<string | null>();

  /** Clock time without seconds, from the API's "HH:mm:ss". */
  protected clock(value: string): string {
    return value.slice(0, 5);
  }
}
