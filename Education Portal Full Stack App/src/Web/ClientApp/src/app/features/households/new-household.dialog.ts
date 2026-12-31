import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { CreateHouseholdCommand, HouseholdsClient } from '../../web-api-client';

/** The server's household code rule (Household.Create): 3 to 20 letters, digits or hyphens, not starting or ending with a hyphen. */
export const HOUSEHOLD_CODE_PATTERN = /^\s*[A-Za-z0-9][A-Za-z0-9-]{1,18}[A-Za-z0-9]\s*$/;

/** Creates a household by its code (EDP-31) and closes with its public id. The server checks the right and that the code is free. */
@Component({
  selector: 'app-new-household-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './new-household.dialog.html',
})
export class NewHouseholdDialog {
  private readonly client = inject(HouseholdsClient);
  private readonly dialogRef = inject<MatDialogRef<NewHouseholdDialog, string>>(MatDialogRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    code: ['', [Validators.required, Validators.pattern(HOUSEHOLD_CODE_PATTERN)]],
  });

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.busy.set(true);
    this.errors.set([]);
    this.client.createHousehold(new CreateHouseholdCommand({ code: this.form.getRawValue().code.trim() })).subscribe({
      next: (id) => this.dialogRef.close(id),
      error: (problem: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(problem));
      },
    });
  }
}
