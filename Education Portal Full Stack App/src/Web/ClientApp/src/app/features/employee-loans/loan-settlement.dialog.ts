import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { employeeLoanAdjustmentLabel } from '../../shared/labels/loan-labels';
import { ToastService } from '../../shared/services/toast.service';
import { EmployeeLoanAdjustmentType, EmployeeLoanClient, EmployeeLoanDto, SettleEmployeeLoanCommand } from '../../web-api-client';
import { dateKey } from '../academic-calendar/academic-calendar.logic';

/** The server's limit (EmployeeLoanAdjustment.NoteMaxLength). */
const NOTE_MAX_LENGTH = 500;

/** The loan whose balance was repaid. */
export type LoanSettlementData = Pick<EmployeeLoanDto, 'id' | 'loanNumber' | 'staffName' | 'remainingBalance'>;

function notInFuture(control: AbstractControl<string>): ValidationErrors | null {
  return control.value > dateKey(new Date()) ? { future: true } : null;
}

/**
 * Records that the balance of one active loan was repaid outside its schedule (EDP-58): an early settlement or a final-exit
 * deduction. The server decides who may record it and refuses the requester and the borrower. Closes with true once saved.
 */
@Component({
  selector: 'app-loan-settlement-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  templateUrl: './loan-settlement.dialog.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoanSettlementDialog {
  protected readonly loan = inject<LoanSettlementData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<LoanSettlementDialog, boolean>>(MatDialogRef);
  private readonly loans = inject(EmployeeLoanClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly types = [EmployeeLoanAdjustmentType.EarlySettlement, EmployeeLoanAdjustmentType.FinalExitDeduction];
  protected readonly typeLabel = employeeLoanAdjustmentLabel;
  protected readonly maxLength = NOTE_MAX_LENGTH;
  protected readonly today = dateKey(new Date());
  protected readonly item = $localize`:@@employeeLoans.settle.item:Loan ${this.loan.loanNumber}:number:, ${this.loan.staffName}:staff:: ${this.loan.remainingBalance}:balance:`;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    type: [EmployeeLoanAdjustmentType.EarlySettlement, [Validators.required]],
    settledOn: [this.today, [Validators.required, notInFuture]],
    note: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(NOTE_MAX_LENGTH)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { type, settledOn, note } = this.form.getRawValue();
    const [year, month, day] = settledOn.split('-').map(Number);
    const command = new SettleEmployeeLoanCommand({ loanId: this.loan.id, type, settledOn: new Date(year, month - 1, day), note: note.trim() });
    this.saving.set(true);
    this.errors.set([]);
    this.loans.settle(this.loan.id, undefined, command).subscribe({
      next: () => {
        this.toast.success($localize`:@@employeeLoans.settle.done:The loan is settled.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
