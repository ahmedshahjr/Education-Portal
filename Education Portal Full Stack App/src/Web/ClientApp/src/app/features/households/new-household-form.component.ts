import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../core/http/problem-details';
import { CreateHouseholdCommand, HouseholdsClient } from '../../web-api-client';

/** The server's household code rule (Household.Create): 3 to 20 letters, digits or hyphens, not starting or ending with a hyphen. */
export const HOUSEHOLD_CODE_PATTERN = /^\s*[A-Za-z0-9][A-Za-z0-9-]{1,18}[A-Za-z0-9]\s*$/;

/** Creates a household by its code (EDP-31). The server checks the right and that the code is free. */
@Component({
  selector: 'app-new-household-form',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule],
  templateUrl: './new-household-form.component.html',
  styleUrl: './households.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NewHouseholdFormComponent {
  /** The new household's public id. */
  readonly created = output<string>();

  private readonly client = inject(HouseholdsClient);

  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    code: ['', [Validators.required, Validators.pattern(HOUSEHOLD_CODE_PATTERN)]],
  });

  protected create(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.busy.set(true);
    this.errors.set([]);
    this.client.createHousehold(new CreateHouseholdCommand({ code: this.form.getRawValue().code.trim() })).subscribe({
      next: (id) => {
        this.busy.set(false);
        this.created.emit(id);
      },
      error: (problem: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(problem));
      },
    });
  }
}
