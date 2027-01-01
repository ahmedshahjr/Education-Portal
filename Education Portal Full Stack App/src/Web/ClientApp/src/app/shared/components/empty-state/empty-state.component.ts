import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { AppIconName } from '../../models/navigation.models';
import { AppIconComponent } from '../app-icon/app-icon.component';

export type EmptyStateTone = 'default' | 'error';

@Component({
  selector: 'app-empty-state',
  imports: [MatButtonModule, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './empty-state.component.html',
  styleUrl: './empty-state.component.css',
})
export class EmptyStateComponent {
  readonly icon = input<AppIconName>('inbox');
  readonly tone = input<EmptyStateTone>('default');
  readonly title = input<string>($localize`:@@empty.title:No records found`);
  readonly description = input<string>($localize`:@@empty.description:Try adjusting your filters or search criteria.`);
  readonly actionLabel = input<string>('');
  readonly action = output<void>();
}
