import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { AppIconName } from '../../models/navigation.models';
import { AppIconComponent } from '../app-icon/app-icon.component';

/**
 * A clear message in a Material card, for a screen the user cannot use (no right, module off) or a page with nothing to show.
 * Projected content (for example a button) goes below the message.
 */
@Component({
  selector: 'app-access-notice',
  imports: [MatCardModule, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './access-notice.component.html',
  styleUrl: './access-notice.component.scss',
})
export class AccessNoticeComponent {
  readonly icon = input<AppIconName>('lock');
  readonly title = input.required<string>();
  readonly message = input.required<string>();
}
