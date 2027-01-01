import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatIconButton } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { AppIconComponent } from '../app-icon/app-icon.component';

/** One option for `type="select"` on `FormInputComponent`. */
export interface FormSelectOption<T = string | number> {
  readonly value: T;
  readonly label: string;
}

export type FormInputType = 'text' | 'email' | 'number' | 'password' | 'tel' | 'textarea' | 'select' | 'date';

@Component({
  selector: 'app-form-input',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatDatepickerModule, MatIconButton, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './form-input.component.html',
  styleUrl: './form-input.component.scss',
})
export class FormInputComponent {
  readonly label = input.required<string>();
  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  readonly control = input.required<FormControl<any>>();
  readonly type = input<FormInputType>('text');
  readonly placeholder = input<string>('');
  readonly hint = input<string>('');
  readonly autocomplete = input<string>('');
  readonly fieldId = input<string>(`mm-input-${Math.random().toString(36).slice(2, 8)}`);
  readonly required = input(false);
  readonly rows = input(3);
  readonly maxLength = input<number | null>(null);
  readonly options = input<readonly FormSelectOption[]>([]);

  /** Adds a button that shows or hides a password while it is typed. Only for password fields. */
  readonly revealable = input(false);

  protected readonly revealed = signal(false);

  /** A password shows as text only while the user has chosen to reveal it. */
  protected readonly effectiveType = computed(() =>
    this.type() === 'password' && this.revealable() && this.revealed() ? 'text' : this.type(),
  );

  /** One button changes its label, so the label is chosen here rather than by two `i18n-aria-label` buttons. */
  protected readonly revealLabel = computed(() =>
    this.revealed() ? $localize`:@@field.hidePassword:Hide password` : $localize`:@@field.showPassword:Show password`,
  );

  protected toggleReveal(): void {
    this.revealed.update((shown) => !shown);
  }
}
