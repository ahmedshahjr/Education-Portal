import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { AccountingClient, CampusDto, RecordBankPayoutCommand } from '../../web-api-client';

/** Maximum length of a payout reference. Mirrors the server rule in BankPayout.ReferenceMaxLength (EDP-47). */
const REFERENCE_MAX_LENGTH = 60;

export interface BankPayoutDialogData {
  readonly campuses: readonly CampusDto[];
  /** The campus the reconciliation is about; empty for every campus. */
  readonly campusId: string;
}

/**
 * Records a payout from a bank or gateway statement (EDP-47). The server refuses a reference that is already recorded in the
 * school. Closes with true once saved.
 */
@Component({
  selector: 'app-bank-payout-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './bank-payout.dialog.html',
})
export class BankPayoutDialog {
  protected readonly data = inject<BankPayoutDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<BankPayoutDialog, boolean>>(MatDialogRef);
  private readonly accounting = inject(AccountingClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly referenceMaxLength = REFERENCE_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    campusId: [this.data.campusId, Validators.required],
    reference: ['', [Validators.required, Validators.maxLength(REFERENCE_MAX_LENGTH)]],
    paidOn: [null as Date | null, Validators.required],
    amount: [0, [Validators.required, Validators.min(0.01)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { campusId, reference, paidOn, amount } = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.accounting.recordPayout(new RecordBankPayoutCommand({ campusId, reference: reference.trim(), paidOn: paidOn!, amount })).subscribe({
      next: () => {
        this.toast.success($localize`:@@reconcile.recordedOk:Payout recorded.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
