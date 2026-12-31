import { formatNumber } from '@angular/common';
import { ChangeDetectionStrategy, Component, ElementRef, inject, LOCALE_ID, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { InvoiceDto, InvoicesClient, PaymentMethod, RecordPaymentCommand } from '../../web-api-client';

const REFERENCE_MAX_LENGTH = 100;

/** Records a manual payment for an invoice's whole total, received now; the server refuses anything else (ADR-013). */
@Component({
  selector: 'app-invoice-payment-dialog',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule, FormDialogComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './invoice-payment.dialog.html',
})
export class InvoicePaymentDialog {
  protected readonly invoice = inject<InvoiceDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<InvoicePaymentDialog, boolean>>(MatDialogRef);
  private readonly invoicesClient = inject(InvoicesClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  private readonly total = `${formatNumber(this.invoice.total, inject(LOCALE_ID), '1.2-2')} ${this.invoice.currencyCode}`;
  protected readonly hint = $localize`:@@invoices.paymentHint:Invoice ${this.invoice.number}:NUMBER:, the whole total of ${this.total}:TOTAL:.`;
  protected readonly methods = Object.values(PaymentMethod);
  protected readonly referenceMax = REFERENCE_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    method: [PaymentMethod.BankTransfer, Validators.required],
    reference: ['', [Validators.required, Validators.maxLength(REFERENCE_MAX_LENGTH)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.invoicesClient
      .recordPayment(
        this.invoice.id,
        new RecordPaymentCommand({ invoiceId: this.invoice.id, amount: this.invoice.total, method: value.method, reference: value.reference.trim(), receivedDate: new Date() })
      )
      .subscribe({
        next: () => {
          this.toast.success($localize`:@@invoices.paymentRecorded:Payment recorded.`);
          this.dialogRef.close(true);
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }
}
