import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { SPLIT_MAX_COUNT, SPLIT_MIN_COUNT } from './fee-invoices.logic';

/** The invoice whose installment count the dialog asks for. */
export interface FeeSplitDialogData {
  readonly number: string;
}

/** Asks how many installments, 2 to 6, to split one invoice into (EDP-41). Closes with the count, or nothing when cancelled. */
@Component({
  selector: 'app-fee-split-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatButtonModule, MatFormFieldModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './fee-split-dialog.component.html',
})
export class FeeSplitDialogComponent {
  protected readonly data = inject<FeeSplitDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<FeeSplitDialogComponent, number>>(MatDialogRef);

  protected readonly counts = Array.from({ length: SPLIT_MAX_COUNT - SPLIT_MIN_COUNT + 1 }, (_, i) => SPLIT_MIN_COUNT + i);
  readonly form = inject(FormBuilder).nonNullable.group({
    count: [SPLIT_MIN_COUNT, [Validators.required, Validators.min(SPLIT_MIN_COUNT), Validators.max(SPLIT_MAX_COUNT)]],
  });

  submit(): void {
    if (this.form.valid) {
      this.dialogRef.close(this.form.controls.count.value);
    }
  }
}
