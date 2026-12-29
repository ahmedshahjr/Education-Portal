import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { VOID_REASON_MAX_LENGTH } from './fee-invoices.logic';

/** The words of one action that needs a reason. */
export interface FeeReasonDialogData {
  readonly title: string;
  readonly action: string;
  readonly number: string;
}

/** Asks for the reason of an action on one invoice, such as a void or a fine waiver (EDP-41). Closes with the trimmed reason. */
@Component({
  selector: 'app-fee-reason-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatButtonModule, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './fee-reason-dialog.component.html',
})
export class FeeReasonDialogComponent {
  protected readonly data = inject<FeeReasonDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<FeeReasonDialogComponent, string>>(MatDialogRef);

  protected readonly maxLength = VOID_REASON_MAX_LENGTH;
  readonly form = inject(FormBuilder).nonNullable.group({
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(VOID_REASON_MAX_LENGTH)]],
  });

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.dialogRef.close(this.form.controls.reason.value.trim());
  }
}
