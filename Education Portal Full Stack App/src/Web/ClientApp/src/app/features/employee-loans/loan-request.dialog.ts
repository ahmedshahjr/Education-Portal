import { ChangeDetectionStrategy, Component, ElementRef, inject, Signal, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { EmployeeLoanClient, RequestEmployeeLoanCommand, UserDetailsDto } from '../../web-api-client';

/** The server's limits (EmployeeLoan.MaxPrincipal, MaxInstallments, ReasonMaxLength), mirrored so a wrong value shows first (EDP-58). */
const LOAN_MAX_PRINCIPAL = 10_000_000;
const LOAN_MAX_INSTALLMENTS = 120;
const REASON_MAX_LENGTH = 500;

export interface LoanRequestData {
  readonly campusId: string;
  readonly campusName: string;
  /** The people a loan can be for; a signal, because the page may still be loading them. */
  readonly staff: Signal<readonly UserDetailsDto[]>;
}

/** Requests a loan for a staff member on a campus (EDP-58). A second person approves it. Closes with true once saved. */
@Component({
  selector: 'app-loan-request-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  templateUrl: './loan-request.dialog.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoanRequestDialog {
  protected readonly data = inject<LoanRequestData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<LoanRequestDialog, boolean>>(MatDialogRef);
  private readonly loans = inject(EmployeeLoanClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly maxPrincipal = LOAN_MAX_PRINCIPAL;
  protected readonly maxInstallments = LOAN_MAX_INSTALLMENTS;
  protected readonly maxLength = REASON_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    staffId: ['', [Validators.required]],
    principal: [0, [Validators.required, Validators.min(0.01), Validators.max(LOAN_MAX_PRINCIPAL)]],
    installmentCount: [1, [Validators.required, Validators.min(1), Validators.max(LOAN_MAX_INSTALLMENTS)]],
    startMonth: [new Date().toISOString().slice(0, 7), [Validators.required]],
    reason: ['', [Validators.required, Validators.maxLength(REASON_MAX_LENGTH)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { startMonth, reason, ...value } = this.form.getRawValue();
    const command = new RequestEmployeeLoanCommand({
      ...value,
      campusId: this.data.campusId,
      startRecoveryMonth: new Date(`${startMonth}-01`),
      reason: reason.trim(),
    });
    this.saving.set(true);
    this.errors.set([]);
    this.loans.requestLoan(undefined, command).subscribe({
      next: () => {
        this.toast.success($localize`:@@employeeLoans.requested:The loan is requested. A second person must approve it.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
