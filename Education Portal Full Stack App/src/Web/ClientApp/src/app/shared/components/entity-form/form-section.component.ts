import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * One group of fields on a form page: its name and a short explanation at the start, the fields in two columns beside
 * them. A field with the class `mm-form-wide` takes the full width.
 */
@Component({
  selector: 'app-form-section',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './form-section.component.html',
  styleUrl: './form-section.component.css',
})
export class FormSectionComponent {
  readonly heading = input.required<string>();
  readonly hint = input('');
}
