import { ChangeDetectionStrategy, Component, input, model } from '@angular/core';
import { AppIconComponent } from '../app-icon/app-icon.component';

/**
 * A search box with a clear button, from the project theme (`Theme Angular/src/app/shared/components/search-input`).
 * Adapted to the engineering rules: no `::ng-deep` (the icon sits in a positioned wrapper) and localised labels.
 */
@Component({
  selector: 'app-search-input',
  imports: [AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './search-input.component.html',
  styleUrl: './search-input.component.scss',
})
export class SearchInputComponent {
  readonly value = model<string>('');
  readonly placeholder = input<string>($localize`:@@search.placeholder:Search...`);
  readonly ariaLabel = input<string>($localize`:@@search.label:Search`);
}
