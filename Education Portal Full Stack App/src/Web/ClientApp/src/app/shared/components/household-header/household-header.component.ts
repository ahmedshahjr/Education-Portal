import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * The household header (EDP-65): a parent's name, the selected child's class and campus, shown above a parent's screens. It only
 * displays what the server sent; the caller passes the class as an already translated label.
 */
@Component({
  selector: 'app-household-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './household-header.component.html',
  styleUrl: './household-header.component.css',
})
export class HouseholdHeaderComponent {
  readonly firstName = input.required<string>();
  readonly lastName = input<string | null>(null);
  readonly classLabel = input<string | null>(null);
  readonly campusName = input<string | null>(null);
}
