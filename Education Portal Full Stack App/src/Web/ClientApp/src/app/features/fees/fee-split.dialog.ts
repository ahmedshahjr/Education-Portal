import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { FeeInvoiceDto, FeeInvoicesClient, SplitFeeInvoiceCommand } from '../../web-api-client';
import { SPLIT_MAX_COUNT, SPLIT_MIN_COUNT } from './fee-invoices.logic';

/** The invoice to split. */
export type FeeSplitDialogData = Pick<FeeInvoiceDto, 'id' | 'number'>;

/** Splits one invoice into 2 to 6 installments (EDP-41). The server refuses one already split. Closes with true once saved. */
@Component({
  selector: 'app-fee-split-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './fee-split.dialog.html',
})
export class FeeSplitDialog {
  protected readonly data = inject<FeeSplitDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<FeeSplitDialog, boolean>>(MatDialogRef);
  private readonly invoices = inject(FeeInvoicesClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly counts = Array.from({ length: SPLIT_MAX_COUNT - SPLIT_MIN_COUNT + 1 }, (_, i) => SPLIT_MIN_COUNT + i);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    count: [SPLIT_MIN_COUNT, [Validators.required, Validators.min(SPLIT_MIN_COUNT), Validators.max(SPLIT_MAX_COUNT)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { count } = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.invoices.splitFeeInvoice(this.data.id, new SplitFeeInvoiceCommand({ invoiceId: this.data.id, count })).subscribe({
      next: () => {
        this.toast.success($localize`:@@fees.split.done:The invoice is split into installments.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
